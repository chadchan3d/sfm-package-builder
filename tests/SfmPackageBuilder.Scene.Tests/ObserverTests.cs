using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.Scene.Hosting;
using static SfmPackageBuilder.Scene.Tests.Harness;

namespace SfmPackageBuilder.Scene.Tests;

/// <summary>
/// HC-T9 positive controls: each detector must find a deliberate violation, or "nothing seen" would prove nothing.
/// The controls marked VisibleControl show something briefly and are left out of the Owner observation.
/// </summary>
[TestClass]
public sealed partial class ObserverTests
{
    public const string Visible = "VisibleControl";

    [TestMethod]
    [TestCategory(Visible)]
    public async Task FindsAWindowShownByAWorkerInItsJob()
    {
        var observer = new WindowObserver("no-such-worker.exe");
        observer.Start();
        var resumed = 0;
        using var cancel = new CancellationTokenSource();

        // Built directly, so the assembly-wide observer does not count this deliberate window.
        using var host = new SceneAnalysisHost(FixtureWorker, Fixture, new SceneAnalysisLimits(), new()
        {
            Launching = (step, process) =>
            {
                if (step == LaunchStep.ProcessCreated)
                {
                    observer.Watch(process.ProcessId, process.JobHandle);
                }
                else if (step == LaunchStep.Resumed)
                {
                    resumed = process.ProcessId;
                }
            }
        });
        var analysis = host.AnalyzeAsync(Request(Session("show-dialog")), cancellationToken: cancel.Token);
        var visible = SpinWait.SpinUntil(() => resumed != 0 && HasVisibleWindow(resumed), 10_000);
        cancel.Cancel();
        await analysis;
        var findings = observer.Finish();
        Assert.IsTrue(visible);
        Assert.IsTrue(findings.Any(finding => finding.StartsWith("dialog with taskbar button 'Fixture' of worker", StringComparison.Ordinal)), string.Join("; ", findings));
    }

    [TestMethod]
    [TestCategory(Visible)]
    public void FindsAConsoleAndItsHostOutsideAnyJob()
    {
        var observer = new WindowObserver("no-such-worker.exe");
        observer.Start();
        using var process = Process.Start(new ProcessStartInfo(FixtureWorker, "--control-console") { UseShellExecute = false })!;
        TestRun.Observer.IgnoreControl(process.Id);
        observer.Watch(process.Id);
        Assert.IsTrue(SpinWait.SpinUntil(() => HasVisibleWindow(process.Id), 10_000));
        Thread.Sleep(100);
        process.Kill();
        process.WaitForExit();
        var findings = string.Join("; ", observer.Finish());
        StringAssert.Contains(findings, $"process conhost.exe started by worker {process.Id}");
        StringAssert.Contains(findings, "console");
        StringAssert.Contains(findings, $"of worker {process.Id}");
    }

    /// <summary>Error reporting shows its dialogs from another process, with the program's name in the title.</summary>
    [TestMethod]
    [TestCategory(Visible)]
    public void FindsABriefDialogAboutAWorkerShownByAnotherProcess()
    {
        var observer = new WindowObserver("control-worker.exe");
        observer.Start();
        var thread = new Thread(() =>
        {
            using var form = new Form { Text = "control-worker.exe - Application Error", Size = new Size(320, 80), StartPosition = FormStartPosition.CenterScreen };
            form.Show();
            for (var i = 0; i < 6; i++)
            {
                Application.DoEvents(); // the title can be read only while the window answers
                Thread.Sleep(10);
            }

            form.Close();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Thread.Sleep(100);
        var findings = string.Join("; ", observer.Finish());
        StringAssert.Contains(findings, "about a worker");
    }

    /// <summary>Shown and destroyed at once: polling cannot see it and its title is already gone.</summary>
    [TestMethod]
    [TestCategory(Visible)]
    public void FindsAWindowThatIsGoneBeforeAnyPoll()
    {
        var observer = new WindowObserver("no-such-worker.exe");
        observer.Start();
        observer.Watch(Environment.ProcessId);
        using var done = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            using (var form = new Form { ShowInTaskbar = false, Size = new Size(120, 60) })
            {
                form.Show();
            }

            done.Wait();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Thread.Sleep(200);
        done.Set();
        thread.Join();
        StringAssert.Contains(string.Join("; ", observer.Finish()), $"of worker {Environment.ProcessId}");
    }

    [TestMethod]
    public void FindsAnUnexpectedProcessInAJobEvenWhenTheCountIsOne()
    {
        using var job = CreateJobObjectW(0, 0);
        using var expected = StartIdle();
        using var intruder = StartIdle();
        try
        {
            Assert.AreNotEqual(0, AssignProcessToJobObject(job, intruder.SafeHandle));
            CollectionAssert.AreEqual(new[] { intruder.Id }, WindowObserver.UnexpectedMembers(job, expected.Id), "One member, but the wrong one.");
            Assert.AreNotEqual(0, AssignProcessToJobObject(job, expected.SafeHandle));
            CollectionAssert.AreEqual(new[] { intruder.Id }, WindowObserver.UnexpectedMembers(job, expected.Id));

            var observer = new WindowObserver("no-such-worker.exe");
            observer.Watch(expected.Id, job);
            observer.Start();
            Thread.Sleep(100);
            StringAssert.Contains(string.Join("; ", observer.Finish()), $"process {intruder.Id} in the job of worker {expected.Id}");
        }
        finally
        {
            expected.Kill();
            intruder.Kill();
        }
    }

    /// <summary>
    /// Windows exempts its console host from the job's process limit, so the job alone would not keep a worker
    /// invisible: the worker must be a GUI program that never asks for a console. The observer must notice one that does.
    /// </summary>
    [TestMethod]
    [TestCategory(Visible)]
    public async Task FindsAConsoleHostInsideTheJob()
    {
        var observer = new WindowObserver("no-such-worker.exe");
        observer.Start();
        using var host = new SceneAnalysisHost(FixtureWorker, Fixture, new SceneAnalysisLimits(), new()
        {
            Launching = (step, process) =>
            {
                if (step == LaunchStep.ProcessCreated)
                {
                    TestRun.Observer.IgnoreControl(process.ProcessId);
                    observer.Watch(process.ProcessId, process.JobHandle);
                }
            }
        });
        var outcome = await host.AnalyzeAsync(Request(Session("console")));
        AssertFailed(outcome, SceneAnalysisClass.InternalFailure);
        StringAssert.Contains(outcome.WorkerDiagnostics, "console 1");
        var findings = string.Join("; ", observer.Finish());
        StringAssert.Contains(findings, "console");
        StringAssert.Contains(findings, "in the job of worker");
        StringAssert.Contains(findings, "process conhost.exe started by worker");
    }

    private static Process StartIdle() => Process.Start(new ProcessStartInfo(FixtureWorker, "--control-idle") { UseShellExecute = false })!;

    private static bool HasVisibleWindow(int processId)
    {
        for (var window = FindWindowExW(0, 0, 0, 0); window != 0; window = FindWindowExW(0, window, 0, 0))
        {
            GetWindowThreadProcessId(window, out var owner);
            if (owner == processId && IsWindowVisible(window) != 0)
            {
                return true;
            }
        }

        return false;
    }

    [LibraryImport("user32")] private static partial nint FindWindowExW(nint parent, nint after, nint type, nint title);
    [LibraryImport("user32")] private static partial int GetWindowThreadProcessId(nint window, out int processId);
    [LibraryImport("user32")] private static partial int IsWindowVisible(nint window);
    [LibraryImport("kernel32")] private static partial SafeFileHandle CreateJobObjectW(nint security, nint name);
    [LibraryImport("kernel32")] private static partial int AssignProcessToJobObject(SafeFileHandle job, SafeProcessHandle process);
}
