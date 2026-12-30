using System.Diagnostics;
using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.Scene.Hosting;
using static SfmPackageBuilder.Scene.Tests.Harness;

namespace SfmPackageBuilder.Scene.Tests;

/// <summary>HC-T5 and the E6 §5.6 lifecycle: cancellation, blocked storage, partial launches, unfinished cleanup, shutdown.</summary>
[TestClass]
public sealed class LifecycleTests
{
    private const long MiB = 1024 * 1024;
    private static readonly TimeSpan IssueLimit = TimeSpan.FromMilliseconds(250); // L9
    private static readonly TimeSpan ConfirmLimit = TimeSpan.FromSeconds(2); // L10
    private static readonly SceneAnalysisLimits ShortConfirmation = new() { TerminationConfirmation = TimeSpan.FromMilliseconds(300) };

    public TestContext TestContext { get; set; } = null!;

    /// <summary>One cancellable analysis with its phases and, once launched, its worker.</summary>
    private sealed class Active : IDisposable
    {
        private readonly CancellationTokenSource cancel = new();
        private long started;

        public Phases Phases { get; } = new();
        public int WorkerId { get; private set; }
        public Task<SceneAnalysisOutcome> Outcome { get; private set; } = null!;
        public TimeSpan Requested { get; private set; }

        public SceneAnalysisTestHooks Track(SceneAnalysisTestHooks? hooks = null) => (hooks ?? new()) with
        {
            Launching = (step, process) =>
            {
                WorkerId = process.ProcessId;
                hooks?.Launching?.Invoke(step, process);
            }
        };

        public void Start(SceneAnalysisHost host, string path)
        {
            started = Stopwatch.GetTimestamp();
            Outcome = host.AnalyzeAsync(Request(path), Phases, cancel.Token);
        }

        public void Cancel()
        {
            Requested = Stopwatch.GetElapsedTime(started);
            cancel.Cancel();
        }

        public void Dispose() => cancel.Dispose();
    }

    [TestMethod]
    [DataRow("before the file is opened")]
    [DataRow("file open")]
    [DataRow("after admission")]
    [DataRow("before finalizing")]
    [DataRow("handoff")]
    public async Task CancelledAtAHostStep(string step)
    {
        using var active = new Active();
        var enabled = true;
        Action? At(string name) => step == name ? () => { if (enabled) { active.Cancel(); } } : null;
        using var host = Host(hooks: active.Track(new()
        {
            BeforeAdmission = At("before the file is opened"),
            SourceOpened = At("file open"),
            AfterAdmission = At("after admission"),
            BeforeFinalize = At("before finalizing"),
            AfterFinalize = At("handoff")
        }));
        var path = Session("graph name=G01");
        active.Start(host, path);
        await AssertCancelled(active, step, path);
        enabled = false;
        await AssertRecovers(host);
    }

    [TestMethod]
    public async Task CancelledWhileInputIsMoving()
    {
        using var active = new Active();
        var offset = 0L;
        using var host = Host(hooks: active.Track(new() { BeforeSourceRead = value => Volatile.Write(ref offset, value) }));
        const long size = 256 * MiB;
        var path = Session("work phase=3", padding: size - 4096);
        active.Start(host, path);
        var (first, second) = await WaitForProgress(() => Volatile.Read(ref offset), 32 * MiB);
        active.Cancel();
        var outcome = await AssertCancelled(active, $"transfer (moving, {first} then {second} bytes sent)", path);
        Assert.IsNull(outcome.Metrics.InputSent);
        Assert.IsTrue(Volatile.Read(ref offset) < size - MiB, "The transfer had already finished.");
        await AssertRecovers(host);
    }

    [TestMethod]
    [DataRow(1, 1, SceneAnalysisPhase.Decoding)]
    [DataRow(2, 3072, SceneAnalysisPhase.Traversing)]
    public async Task CancelledWhileTheWorkerIsBusy(int phase, int touchedMiB, SceneAnalysisPhase expected)
    {
        using var active = new Active();
        using var host = Host(hooks: active.Track());
        var path = Session($"work phase={phase} touch={touchedMiB}");
        active.Start(host, path);
        await active.Phases.Reached(expected);
        using var worker = Process.GetProcessById(active.WorkerId);
        long resident = 0, committed = 0;
        Assert.IsTrue(
            SpinWait.SpinUntil(() =>
            {
                worker.Refresh();
                (resident, committed) = (worker.WorkingSet64, worker.PrivateMemorySize64);
                return resident >= touchedMiB * MiB;
            }, 20_000), $"resident {resident}");
        var before = worker.TotalProcessorTime;
        await Task.Delay(100);
        worker.Refresh();
        var busy = worker.TotalProcessorTime - before;
        Assert.AreEqual(expected, active.Phases.Last);
        Assert.IsTrue(busy > TimeSpan.Zero, "The worker was idle.");
        active.Cancel();
        var outcome = await AssertCancelled(active, $"{expected} (cpu {busy.TotalMilliseconds:F0} ms of the last 100, resident {resident}, private {committed})", path);
        Assert.IsTrue(outcome.Metrics.WorkerPeakCommitBytes >= touchedMiB * MiB);
        await AssertRecovers(host);
    }

    [TestMethod]
    public async Task CancelledWhileTheResultIsBeingValidated()
    {
        using var active = new Active();
        var received = 0L;
        using var host = Host(hooks: active.Track(new() { OutputReceived = value => Volatile.Write(ref received, value) }));
        const long size = 256 * MiB;
        var path = Session($"large shape=channels bytes={size}");
        active.Start(host, path);
        var (first, second) = await WaitForProgress(() => Volatile.Read(ref received), 64 * MiB);
        active.Cancel();
        var outcome = await AssertCancelled(active, $"validation (moving, {first} then {second} bytes validated)", path);
        Assert.IsNull(outcome.Metrics.ResultValidated);
        Assert.IsTrue(outcome.Metrics.OutputBytes < size - MiB, $"{outcome.Metrics.OutputBytes}");
        await AssertRecovers(host);
    }

    [TestMethod]
    public async Task CancelledDuringTheEarlyClosureInterval()
    {
        using var active = new Active();
        using var closed = new ManualResetEventSlim();
        using var host = Host(hooks: active.Track(new() { PipeClosedEarly = closed.Set }));
        var path = Session("close-stdout ms=60000 code=0");
        active.Start(host, path);
        Assert.IsTrue(closed.Wait(10_000));
        active.Cancel();
        await AssertCancelled(active, "early closure", path);
        await AssertRecovers(host);
    }

    /// <summary>A real open, waiting inside Windows. Cancellation and the deadline must both end it and release the file.</summary>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RealBlockedOpenIsCancelled(bool deadline)
    {
        var path = Session("graph name=G01");
        using var active = new Active();
        using var host = Host(deadline ? new() { Deadline = TimeSpan.FromMilliseconds(600) } : null, active.Track());
        SceneAnalysisOutcome outcome;
        using (var blocked = new BlockedOpen(path))
        {
            active.Start(host, path);
            Assert.IsTrue(blocked.WaitForBlockedOpen(), "The open never blocked.");
            await Task.Delay(300);
            Assert.IsFalse(active.Outcome.IsCompleted, "The open was not blocked.");
            if (!deadline)
            {
                active.Cancel();
            }

            outcome = await active.Outcome.WaitAsync(TimeSpan.FromSeconds(10));
        }

        AssertReleased(path);
        AssertFailed(outcome, deadline ? SceneAnalysisClass.TooSlow : SceneAnalysisClass.Cancelled, deadline ? "deadline" : "user-cancel");
        Assert.IsFalse(outcome.Metrics.CleanupOutstanding);
        Assert.AreEqual(0, active.WorkerId, "Nothing may be launched.");
        ReportRelease(deadline ? "real blocked open, deadline" : "real blocked open, cancel", outcome);
        await AssertRecovers();
    }

    /// <summary>A real ReadFile, waiting inside Windows, during the header check and during the transfer.</summary>
    [TestMethod]
    [DataRow(20)]
    [DataRow(200_000)]
    public async Task RealBlockedReadIsCancelled(int available)
    {
        var path = Session("work phase=1", padding: MiB);
        using var blocked = new BlockedRead(File.ReadAllBytes(path), available);
        using var active = new Active();
        using var host = Host(hooks: active.Track(new() { ReadSource = blocked.Read }));
        active.Start(host, path);
        Assert.IsTrue(blocked.Blocking.Wait(10_000));
        await Task.Delay(300);
        Assert.IsFalse(active.Outcome.IsCompleted);
        Assert.IsTrue(IsHeld(path));
        active.Cancel();
        var outcome = await AssertCancelled(active, $"real blocked read after {available} bytes", path);
        Assert.IsTrue(blocked.WasCancelledByWindows, $"The read ended with {blocked.Error}.");
        Assert.AreEqual(available > 100, active.WorkerId != 0);
        ReportRelease($"real blocked read after {available} bytes", outcome);
        await AssertRecovers();
    }

    /// <summary>A delay in the host, not blocked I/O: the open succeeds, or the read fails, well after the cancel.</summary>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task LateAdmissionResultIsReleasedBeforeCancelledIsReported(bool fails)
    {
        using var active = new Active();
        using var opened = new ManualResetEventSlim();
        using var go = new ManualResetEventSlim();
        var reads = 0;
        using var host = Host(hooks: active.Track(new()
        {
            SourceOpened = fails ? null : () => { opened.Set(); go.Wait(); },
            ReadSource = (_, _) =>
            {
                reads++;
                opened.Set();
                go.Wait();
                throw new IOException("late failure");
            }
        }));
        var path = Session("graph name=G01");
        active.Start(host, path);
        Assert.IsTrue(opened.Wait(10_000));
        active.Cancel();
        await Task.Delay(700);
        Assert.IsFalse(active.Outcome.IsCompleted, "Cancelled was reported while the file was still in use.");
        Assert.AreEqual(SceneAnalysisPhase.Stopping, active.Phases.Last, "The request was not acknowledged.");
        go.Set();
        await AssertCancelled(active, fails ? "late failure" : "late success", path);
        Assert.AreEqual(fails ? 1 : 0, reads, "No read may start after the cancel.");
        Assert.AreEqual(0, active.WorkerId);
    }

    /// <summary>Storage that never answers must not be reported as cancelled, and blocks new work until it is released.</summary>
    [TestMethod]
    public async Task UnreleasableSourceIsReportedAndKeepsItsOwner()
    {
        using var active = new Active();
        using var opened = new ManualResetEventSlim();
        using var go = new ManualResetEventSlim();
        using var host = Host(ShortConfirmation, active.Track(new() { SourceOpened = () => { opened.Set(); go.Wait(); } }));
        var path = Session("graph name=G01");
        active.Start(host, path);
        Assert.IsTrue(opened.Wait(5000));
        Assert.IsTrue(IsHeld(path));
        active.Cancel();
        var outcome = await active.Outcome;
        AssertFailed(outcome, SceneAnalysisClass.InternalFailure, "cleanup-outstanding");
        Assert.IsTrue(outcome.Metrics.CleanupOutstanding);
        Assert.IsNull(outcome.Metrics.SourceReleased);
        Assert.IsTrue(outcome.Metrics.Elapsed - active.Requested < TimeSpan.FromSeconds(1.5));
        Assert.IsTrue(IsHeld(path));
        host.Dispose();
        using var next = Host();
        AssertFailed(await next.AnalyzeAsync(Request(Session("graph name=G01"))), SceneAnalysisClass.InternalFailure, "blocked-by-previous-cleanup");
        go.Set();
        await AssertRecovers(next);
        AssertReleased(path);
    }

    /// <summary>Injected loss of confirmation, with a pump really holding the source and the worker's pipes.</summary>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task UnconfirmedTerminationKeepsEverythingUntilBothSidesFinish(bool pumpFinishesFirst)
    {
        using var active = new Active();
        using var held = new ManualResetEventSlim();
        using var go = new ManualResetEventSlim();
        var confirm = false;
        var lateRead = false;
        using var host = Host(ShortConfirmation, active.Track(new()
        {
            ConfirmTermination = () => Volatile.Read(ref confirm),
            BeforeSourceRead = offset =>
            {
                if (offset > 0)
                {
                    lateRead |= held.IsSet;
                    held.Set();
                    go.Wait();
                }
            }
        }));
        var path = Session("work phase=3", padding: MiB);
        active.Start(host, path);
        Assert.IsTrue(held.Wait(10_000));
        active.Cancel();
        var outcome = await active.Outcome;
        AssertFailed(outcome, SceneAnalysisClass.TerminationNotConfirmed, "termination-unconfirmed");
        Assert.IsNull(outcome.Metrics.TerminationConfirmed);
        Assert.IsTrue(outcome.Metrics.CleanupOutstanding);

        // Closing the editor and opening it again must not get around the block.
        host.Dispose();
        using var next = Host();
        async Task Blocked(SceneAnalysisClass expected, string code) =>
            AssertFailed(await next.AnalyzeAsync(Request(Session("graph name=G01"))), expected, code);
        await Blocked(SceneAnalysisClass.TerminationNotConfirmed, "blocked-by-previous-worker");
        Assert.IsTrue(IsHeld(path), "The source was closed under a running pump.");
        if (pumpFinishesFirst)
        {
            go.Set();
            Assert.IsTrue(SpinWait.SpinUntil(() => !IsHeld(path), 2000));
            await Blocked(SceneAnalysisClass.TerminationNotConfirmed, "blocked-by-previous-worker");
            Volatile.Write(ref confirm, true);
        }
        else
        {
            Volatile.Write(ref confirm, true);
            await Task.Delay(200);
            Assert.IsTrue(IsHeld(path));
            await Blocked(SceneAnalysisClass.InternalFailure, "blocked-by-previous-cleanup");
            go.Set();
        }

        await AssertRecovers(next);
        AssertReleased(path);
        Assert.IsFalse(lateRead, "The pump read again after the cancel.");
        Assert.AreEqual(SceneAnalysisClass.TerminationNotConfirmed, outcome.Class, "Late confirmation never rewrites the outcome.");
    }

    /// <summary>The worker is confirmed gone in time but a pump is not: a separate defect, not an L10 failure.</summary>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task StalledHostCleanupIsNotReportedAsUnconfirmedTermination(bool deadline)
    {
        using var active = new Active();
        using var held = new ManualResetEventSlim();
        using var go = new ManualResetEventSlim();
        var limits = deadline ? ShortConfirmation with { Deadline = TimeSpan.FromSeconds(1) } : ShortConfirmation;
        using var host = Host(limits, active.Track(new() { BeforeSourceRead = _ => { held.Set(); go.Wait(); } }));
        var path = Session("work phase=3");
        active.Start(host, path);
        Assert.IsTrue(held.Wait(10_000));
        if (!deadline)
        {
            active.Cancel();
        }

        var outcome = await active.Outcome;
        AssertFailed(outcome, deadline ? SceneAnalysisClass.TooSlow : SceneAnalysisClass.InternalFailure, deadline ? "deadline" : "cleanup-outstanding");
        Assert.IsNotNull(outcome.Metrics.TerminationConfirmed);
        Assert.IsTrue(outcome.Metrics.CleanupOutstanding);
        go.Set();
        await AssertRecovers(host);
        AssertReleased(path);
    }

    [TestMethod]
    public async Task WaitingForAnotherHostIsCancellableAndNeverOverlaps()
    {
        using var running = new Active();
        using var waiting = new Active();
        using var first = Host(hooks: running.Track());
        using var second = Host(hooks: waiting.Track());
        running.Start(first, Session("work phase=1"));
        await running.Phases.Reached(SceneAnalysisPhase.Decoding);
        waiting.Start(second, Session("graph name=G01"));
        await Task.Delay(200);
        Assert.IsFalse(waiting.Outcome.IsCompleted);
        waiting.Cancel();
        AssertFailed(await waiting.Outcome.WaitAsync(TimeSpan.FromSeconds(1)), SceneAnalysisClass.Cancelled, "user-cancel");
        Assert.AreEqual(0, waiting.WorkerId);
        Assert.IsFalse(running.Outcome.IsCompleted, "Another host's analysis must not be disturbed.");
        var queued = second.AnalyzeAsync(Request(Session("graph name=G03")));
        running.Cancel();
        AssertFailed(await running.Outcome, SceneAnalysisClass.Cancelled, "user-cancel");
        Assert.AreEqual(SceneAnalysisClass.Accepted, (await queued).Class);
    }

    [TestMethod]
    public async Task EveryPartialLaunchIsEndedAndConfirmed()
    {
        await AssertRecovers();
        using var self = Process.GetCurrentProcess();
        int handles = 0, held = 0;
        for (var round = 0; round < 6; round++)
        {
            foreach (var step in Enum.GetValues<LaunchStep>())
            {
                foreach (var fault in new[] { "launch", "host", "cancel" })
                {
                    using var active = new Active();
                    var seen = 0;
                    var wasGone = true;
                    using var host = Host(hooks: active.Track(new()
                    {
                        Launching = (reached, process) =>
                        {
                            if (reached != step)
                            {
                                return;
                            }

                            seen = process.ProcessId;
                            wasGone = process.IsGone;
                            if (fault == "cancel")
                            {
                                active.Cancel();
                                return;
                            }

                            throw fault == "launch" ? new WorkerLaunchException("synthetic", 5) : new InvalidOperationException();
                        }
                    }));
                    var path = Session("work phase=1");
                    active.Start(host, path);
                    var outcome = await active.Outcome;
                    var name = $"{step} {fault}: {outcome.Class} {outcome.Code}";
                    Assert.AreEqual(
                        fault switch { "launch" => SceneAnalysisClass.InstallationProblem, "host" => SceneAnalysisClass.InternalFailure, _ => SceneAnalysisClass.Cancelled },
                        outcome.Class, name);
                    Assert.AreEqual(step >= LaunchStep.ProcessCreated, seen != 0, name);
                    Assert.AreEqual(seen == 0, wasGone, $"{name}: a suspended worker must not count as gone.");
                    Assert.IsFalse(seen != 0 && IsRunning(seen), name);
                    Assert.IsFalse(outcome.Metrics.CleanupOutstanding, name);
                    AssertReleased(path);
                }
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            self.Refresh();
            held = self.HandleCount - TestRun.Observer.HeldHandles; // the observer keeps one per worker on purpose
            handles = round == 1 ? held : handles;
        }

        TestContext.WriteLine($"MEASURE partial-launch handles: after-36={handles} after-108={held}");
        Assert.IsTrue(held <= handles + 15, $"{handles} grew to {held}");
        await AssertRecovers();
    }

    [TestMethod]
    public async Task ShutdownDuringAnalysisAndAtHandoffPublishesNothing()
    {
        using (var active = new Active())
        {
            var host = Host(hooks: active.Track());
            var path = Session("work phase=2");
            active.Start(host, path);
            await active.Phases.Reached(SceneAnalysisPhase.Traversing);
            host.Dispose();
            AssertFailed(await active.Outcome, SceneAnalysisClass.Cancelled, "host-shutdown");
            Assert.IsFalse(IsRunning(active.WorkerId));
            AssertReleased(path);
            Assert.ThrowsExactly<ObjectDisposedException>(() => { _ = host.AnalyzeAsync(Request(path)); });
        }

        SceneAnalysisHost? late = null;
        late = Host(hooks: new() { AfterFinalize = () => late!.Dispose() });
        var outcome = await late.AnalyzeAsync(Request(Session("graph name=G01")));
        AssertFailed(outcome, SceneAnalysisClass.Cancelled, "cancelled-during-handoff");
        Assert.IsFalse(late.IsCurrent(outcome));

        SceneAnalysisHost? early = null;
        early = Host(hooks: new() { BeforeFinalize = () => early!.Dispose() });
        AssertFailed(await early.AnalyzeAsync(Request(Session("graph name=G01"))), SceneAnalysisClass.Cancelled, "host-shutdown");
        await AssertRecovers();
    }

    [TestMethod]
    [DataRow(SceneAnalysisPhase.Checking)]
    [DataRow(SceneAnalysisPhase.Transferring)]
    [DataRow(SceneAnalysisPhase.Decoding)]
    [DataRow(SceneAnalysisPhase.Validating)]
    [DataRow(SceneAnalysisPhase.Stopping)]
    public async Task ShutdownInsideAProgressCallbackDoesNotDeadlock(SceneAnalysisPhase at)
    {
        SceneAnalysisHost? host = null;
        using var cancel = new CancellationTokenSource();
        host = Host();
        var phases = new Phases(phase =>
        {
            if (phase == at)
            {
                host.Dispose();
            }
            else if (at == SceneAnalysisPhase.Stopping && phase == SceneAnalysisPhase.Decoding)
            {
                cancel.Cancel();
            }
        });
        var path = Session("work phase=3");
        var outcome = await host.AnalyzeAsync(Request(path), phases, cancel.Token).WaitAsync(TimeSpan.FromSeconds(10));
        AssertFailed(outcome, SceneAnalysisClass.Cancelled);
        AssertReleased(path);
        await AssertRecovers();
    }

    /// <summary>One UI thread: progress is delivered synchronously to it, and it shuts the host down from there and from its own code.</summary>
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ShutdownOnASingleUiThreadDoesNotDeadlock(bool insideCallback)
    {
        SceneAnalysisOutcome? outcome = null;
        Exception? failure = null;
        var longest = TimeSpan.Zero;
        var path = Session("work phase=3");
        var thread = new Thread(() =>
        {
            using var form = new Form { ShowInTaskbar = false };
            _ = form.Handle; // created, never shown
            var host = Host();
            void Shutdown()
            {
                var begun = Stopwatch.GetTimestamp();
                host.Dispose();
                longest = Stopwatch.GetElapsedTime(begun);
            }

            var phases = new Phases(phase => form.Invoke(() =>
            {
                if (phase == SceneAnalysisPhase.Traversing)
                {
                    if (insideCallback)
                    {
                        Shutdown();
                    }
                    else
                    {
                        form.BeginInvoke(Shutdown);
                    }
                }
            }));
            async void Begin(object? sender, EventArgs args)
            {
                Application.Idle -= Begin;
                try
                {
                    outcome = await host.AnalyzeAsync(Request(path), phases);
                }
                catch (Exception exception)
                {
                    failure = exception;
                }

                Application.ExitThread();
            }

            Application.Idle += Begin;
            Application.Run();
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.IsTrue(thread.Join(15_000), "Deadlock.");
        Assert.IsNull(failure, failure?.ToString());
        AssertFailed(outcome!, SceneAnalysisClass.Cancelled, "host-shutdown");
        Assert.IsTrue(longest < TimeSpan.FromMilliseconds(100), $"Dispose held the UI thread for {longest}.");
        AssertReleased(path);
    }

    private static async Task<(long First, long Second)> WaitForProgress(Func<long> read, long atLeast)
    {
        var started = Stopwatch.GetTimestamp();
        while (read() < atLeast)
        {
            Assert.IsTrue(Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(20), $"{read()}");
            await Task.Delay(1); // never spin: a busy loop starves the worker, which runs below normal priority
        }

        var first = read();
        while (read() == first)
        {
            Assert.IsTrue(Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(20), "No progress.");
            Thread.Sleep(0);
        }

        return (first, read());
    }

    private async Task<SceneAnalysisOutcome> AssertCancelled(Active active, string name, string path)
    {
        var outcome = await active.Outcome.WaitAsync(TimeSpan.FromSeconds(10));
        AssertReleased(path); // first attempt, immediately at completion
        AssertFailed(outcome, SceneAnalysisClass.Cancelled);
        var m = outcome.Metrics;
        Assert.IsFalse(m.CleanupOutstanding);
        Assert.IsNotNull(m.SourceReleased);
        Assert.IsFalse(active.WorkerId != 0 && IsRunning(active.WorkerId));
        if (m.TerminationIssued is { } issued)
        {
            Assert.IsTrue(issued - active.Requested <= IssueLimit, $"issued {issued}, requested {active.Requested}");
            Assert.IsTrue(m.TerminationConfirmed - issued <= ConfirmLimit, $"confirmed {m.TerminationConfirmed}, issued {issued}");
        }

        TestContext.WriteLine($"MEASURE cancel {name}: request-to-issue-ms={(m.TerminationIssued - active.Requested)?.TotalMilliseconds:F2} "
            + $"issue-to-zero-ms={(m.TerminationConfirmed - m.TerminationIssued)?.TotalMilliseconds:F1} request-to-source-release-ms={(m.SourceReleased - active.Requested)?.TotalMilliseconds:F1} "
            + $"request-to-cleanup-ms={(m.CleanupCompleted - active.Requested)?.TotalMilliseconds:F1} worker-peak-commit={m.WorkerPeakCommitBytes}");
        return outcome;
    }

    private void ReportRelease(string name, SceneAnalysisOutcome outcome) => TestContext.WriteLine(
        $"MEASURE {name}: cause-to-release-ms={(outcome.Metrics.SourceReleased - outcome.Metrics.CauseRecorded)?.TotalMilliseconds:F2}");
}
