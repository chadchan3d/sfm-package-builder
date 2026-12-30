using System.Diagnostics;
using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.Scene.Hosting;
using SfmPackageBuilder.Scene.Protocol;
using static SfmPackageBuilder.Scene.Tests.Harness;

namespace SfmPackageBuilder.Scene.Tests;

/// <summary>HC-T3, T4, T6, T8 (worker and host faults), T11 and T13 with synthetic workers. HC-T5 is in LifecycleTests.</summary>
[TestClass]
public sealed class HostingTests
{
    private const long HalfGiB = 512L * 1024 * 1024;
    private static readonly TimeSpan ConfirmLimit = TimeSpan.FromSeconds(2);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("exit code=1397768705", SceneAnalysisClass.MemoryExhausted, "worker-memory")]
    [DataRow("exit code=1397768706", SceneAnalysisClass.Damaged, "worker-damaged-document")]
    [DataRow("damaged", SceneAnalysisClass.Damaged, "worker-damaged-document")]
    [DataRow("exit code=1397768707", SceneAnalysisClass.InternalFailure, "worker-input")]
    [DataRow("exit code=0", SceneAnalysisClass.InternalFailure, "incomplete-output")]
    [DataRow("exit code=1", SceneAnalysisClass.InternalFailure, "worker-exit-00000001")]
    [DataRow("exit code=259", SceneAnalysisClass.InternalFailure, "worker-exit-00000103")]
    [DataRow("exit code=1397768833", SceneAnalysisClass.InternalFailure, "worker-exit-53504281")]
    [DataRow("throw-other-thread", SceneAnalysisClass.InternalFailure, null)]
    [DataRow("failfast", SceneAnalysisClass.InternalFailure, null)]
    public async Task ControlledAndAbnormalExitsAreClassified(string scenario, SceneAnalysisClass expected, string? code) =>
        AssertFailed(await Run(scenario), expected, code);

    [TestMethod]
    [DataRow("truncate=300", 1397768705, SceneAnalysisClass.MemoryExhausted, "worker-memory")]
    [DataRow("truncate=300", 1397768706, SceneAnalysisClass.Damaged, "worker-damaged-document")]
    [DataRow("truncate=-1", 0, SceneAnalysisClass.InternalFailure, "incomplete-output")]
    [DataRow("send=R", 0, SceneAnalysisClass.InternalFailure, "incomplete-output")]
    public async Task TruncatedOutputFollowsTheReservedStatus(string options, int exit, SceneAnalysisClass expected, string code)
    {
        // The graph fixture's own bytes are not available here, so send a RESULT that is a valid prefix.
        const string prefix = "{\"schemaVersion\":1,\"workerBuild\":\"fixture-worker/1\",\"ruleset\":\"fixture-ruleset/1\",\"input\":{\"length\":@LEN@,\"sha256\":\"@SHA@\"},\"document\":{\"encoding\":\"binary\",\"encodingVersion\":5,\"format\":\"sfm_session\",\"formatVersion\":20,\"rootClass\":0,\"rootName\":-1},\"counts\":{\"elements\":1,\"stubs\":0,\"attributes\":0,\"arrayItems\":0,\"references\":0,\"passes\":1},\"reachability\":{\"reachable\":1,\"unreachable\":0},\"strings\":[\"C\"],\"slots\":[],\"contexts\":{\"elements\":[],\"attributes\":[],\"maps\":[],\"records\":[],\"sets\":[],\"relations\":[],\"channels\":[]},\"occurrences\":[],\"findings\":[],\"diagnostics\":[]}";
        AssertFailed(await Run($"template count=0 {options} exit={exit}", System.Text.Encoding.ASCII.GetBytes(prefix)), expected, code);
        AssertFailed(
            await Run("template count=0 exit=1397768705", System.Text.Encoding.ASCII.GetBytes(prefix)), SceneAnalysisClass.InternalFailure, "exit-after-result");
        AssertFailed(
            await Run("template frame=9 count=0 exit=1397768705", System.Text.Encoding.ASCII.GetBytes(prefix)), SceneAnalysisClass.InternalFailure, "frame-unknown");
    }

    [TestMethod]
    public async Task EarlyPipeClosureWaitsBrieflyForTheWorkersOwnExit()
    {
        AssertFailed(await Run("close-stdout ms=700 code=1397768705"), SceneAnalysisClass.MemoryExhausted, "worker-memory");

        var expired = await Run("close-stdout ms=60000 code=1397768705");
        AssertFailed(expired, SceneAnalysisClass.InternalFailure, "early-pipe-closure");
        Assert.IsTrue(expired.Metrics.Elapsed < TimeSpan.FromSeconds(5), $"{expired.Metrics.Elapsed}");
        AssertConfirmed(expired);
    }

    [TestMethod]
    public async Task BrokenInputPipeIsNeverASourceFailure()
    {
        const long large = 8 * 1024 * 1024;
        using var host = Host();
        AssertFailed(await host.AnalyzeAsync(Request(Session("stop-reading-exit", padding: large))), SceneAnalysisClass.MemoryExhausted, "worker-memory");
        AssertFailed(
            await host.AnalyzeAsync(Request(Session("stop-reading-exit damaged=1", padding: large))), SceneAnalysisClass.InternalFailure, "damaged-before-input-complete");
        AssertFailed(await host.AnalyzeAsync(Request(Session("stop-reading-hang", padding: large))), SceneAnalysisClass.InternalFailure, "early-pipe-closure");
    }

    [TestMethod]
    public async Task HostSideInputFaultsFailClosed()
    {
        AssertFailed(await Run("graph name=G01", hooks: new() { OmitTrailer = true }), SceneAnalysisClass.InternalFailure, "worker-input");
        AssertFailed(
            await Run("graph name=G01", hooks: new() { RewriteTrailer = hash => [.. hash.Select(value => (byte)~value)] }), SceneAnalysisClass.InternalFailure, "worker-input");

        using var host = Host(hooks: new() { BeforeSourceRead = offset => { if (offset > 0) { throw new IOException("synthetic read failure"); } } });
        AssertFailed(
            await host.AnalyzeAsync(Request(Session("graph name=G01", padding: 1024 * 1024))), SceneAnalysisClass.InputUnavailable, "source-read");
    }

    [TestMethod]
    public async Task SourceCannotBeSwappedWhileItIsAnalyzed()
    {
        var path = Session("graph name=G01");
        var expected = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path)));
        var refused = 0;
        void Try(Action attack)
        {
            try
            {
                attack();
            }
            catch (IOException)
            {
                refused++;
            }
        }

        using var host = Host(hooks: new()
        {
            AfterAdmission = () =>
            {
                Try(() => File.WriteAllText(path, "changed"));
                Try(() => File.Delete(path));
                Try(() => File.Move(path, path + ".moved"));
                Try(() => File.Replace(Session("other"), path, null));
            }
        });
        var outcome = await host.AnalyzeAsync(Request(path));
        Assert.AreEqual(SceneAnalysisClass.Accepted, outcome.Class, outcome.Code);
        Assert.AreEqual(4, refused);
        Assert.AreEqual(expected, outcome.Snapshot!.Input.Sha256);
        Assert.AreEqual(expected, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))), "The user's file must not change.");
        File.Delete(path); // the handle was released
    }

    [TestMethod]
    public async Task OutputFloodsDoNotDeadlock()
    {
        var error = await Run("stderr-flood");
        Assert.AreEqual(SceneAnalysisClass.Accepted, error.Class, error.Code);
        Assert.AreEqual(64 * 1024, error.WorkerDiagnostics.Length);
        AssertFailed(await Run("stdout-flood", new byte[65536]), SceneAnalysisClass.InternalFailure, "json-member");
    }

    [TestMethod]
    public async Task MemoryLimitsGiveTheApprovedMessage()
    {
        const string approved = "Scene analysis stopped because it ran out of memory. Package Builder limits scene analysis to 10 GiB. Your scene file was not changed.";
        var limits = new SceneAnalysisLimits { WorkerMemoryBytes = HalfGiB };

        var native = await Run("native-memory", limits: limits);
        AssertFailed(native, SceneAnalysisClass.MemoryExhausted, "job-memory-limit");
        AssertConfirmed(native);

        // Default runtime ceiling: 75% of the job limit, so no job event.
        var managed = await Run("managed-memory", limits: limits);
        AssertFailed(managed, SceneAnalysisClass.MemoryExhausted, "worker-memory");

        // HC-T3: ceiling raised above the job limit, so the job event decides.
        var raised = await Run("managed-memory", limits: limits, hooks: new()
        {
            WorkerEnvironment = new Dictionary<string, string> { ["DOTNET_GCHeapHardLimit"] = "0x40000000" }
        });
        AssertFailed(raised, SceneAnalysisClass.MemoryExhausted, "job-memory-limit");
        foreach (var outcome in new[] { native, managed, raised })
        {
            Assert.AreEqual(approved, outcome.UserMessage);
            Assert.IsTrue(outcome.Metrics.WorkerPeakCommitBytes <= HalfGiB, $"{outcome.Metrics.WorkerPeakCommitBytes}");
            Report(outcome.Code, outcome);
        }
    }

    [TestMethod]
    public async Task DeadlineEndsAWorkerHoldingTwoGiB()
    {
        var outcome = await Run("hang phase=2 commit=2048", limits: new SceneAnalysisLimits { Deadline = TimeSpan.FromSeconds(3) });
        AssertFailed(outcome, SceneAnalysisClass.TooSlow, "deadline");
        Assert.IsTrue(outcome.Metrics.WorkerPeakCommitBytes >= 2 * 1024L * 1024 * 1024, $"{outcome.Metrics.WorkerPeakCommitBytes}");
        AssertConfirmed(outcome);
        Report("deadline", outcome);
    }

    [TestMethod]
    public async Task HostDeathEndsTheWorker()
    {
        using var probe = StartProbe(FixtureWorker, Session("hang"));
        var line = await probe.StandardOutput.ReadLineAsync();
        using var worker = Process.GetProcessById(int.Parse(line!.Split(' ')[1]));
        await Task.Delay(300);
        Assert.IsFalse(worker.HasExited);
        var killed = Stopwatch.GetTimestamp();
        probe.Kill();
        Assert.IsTrue(worker.WaitForExit(ConfirmLimit));
        TestContext.WriteLine($"MEASURE host-death worker-gone-ms={Stopwatch.GetElapsedTime(killed).TotalMilliseconds:F1}");
    }

    [TestMethod]
    public async Task ANewRequestReplacesTheRunningOneWithoutOverlap()
    {
        var workers = new List<int>();
        var overlap = false;
        using var host = Host(hooks: new()
        {
            Launching = (step, process) =>
            {
                if (step == LaunchStep.ProcessCreated)
                {
                    overlap |= workers.Any(IsRunning);
                    workers.Add(process.ProcessId);
                }
            }
        });
        var decoding = new Phases();
        var first = host.AnalyzeAsync(Request(Session("hang phase=1")), decoding);
        await decoding.Reached(SceneAnalysisPhase.Decoding);
        var burst = Enumerable.Range(0, 5).Select(_ => host.AnalyzeAsync(Request(Session("hang phase=1")))).ToArray();
        var last = await host.AnalyzeAsync(Request(Session("graph name=G03")));
        Assert.AreEqual(SceneAnalysisClass.Accepted, last.Class, last.Code);
        Assert.IsTrue(host.IsCurrent(last));
        foreach (var outcome in (SceneAnalysisOutcome[])[await first, .. await Task.WhenAll(burst)])
        {
            AssertFailed(outcome, SceneAnalysisClass.Cancelled, "replaced");
            Assert.IsFalse(host.IsCurrent(outcome));
        }

        Assert.IsFalse(overlap, "Two workers were alive at once.");
    }

    [TestMethod]
    public async Task G17_StaleResultIsDiscardedAfterValidation()
    {
        SceneAnalysisHost? host = null;
        Task<SceneAnalysisOutcome>? second = null;
        using var created = host = Host(hooks: new()
        {
            BeforeFinalize = () => second ??= host!.AnalyzeAsync(Request(Session("graph name=G05")))
        });
        var stale = await host.AnalyzeAsync(Request(Session("graph name=G01")));
        AssertFailed(stale, SceneAnalysisClass.Cancelled, "replaced");
        var current = await second!;
        Assert.AreEqual(SceneAnalysisClass.Accepted, current.Class, current.Code);
        Assert.IsTrue(host.IsCurrent(current));
    }

    [TestMethod]
    public async Task G16_AcceptedSnapshotIsImmutable()
    {
        var path = Session("graph name=G06");
        using var host = Host();
        var snapshot = (await host.AnalyzeAsync(Request(path))).Snapshot!;
        var before = Facts.Describe(snapshot);
        File.WriteAllText(path, "replaced");
        await host.AnalyzeAsync(Request(Session("graph name=G18")));
        host.Dispose();
        GC.Collect();
        CollectionAssert.AreEqual(before, Facts.Describe(snapshot));

        foreach (var type in typeof(SceneAnalysisSnapshot).Assembly.GetExportedTypes().Where(type => type.Namespace == typeof(SceneAnalysisSnapshot).Namespace))
        {
            Assert.AreEqual(0, type.GetFields().Count(field => !field.IsInitOnly && !field.IsLiteral && !type.IsEnum), type.Name);
            foreach (var property in type.GetProperties())
            {
                var initOnly = property.SetMethod?.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(System.Runtime.CompilerServices.IsExternalInit)) ?? true;
                Assert.IsTrue(initOnly && !property.PropertyType.IsArray, $"{type.Name}.{property.Name}");
            }

            Assert.IsFalse(type.GetMethods().Any(method => method.ReturnType.IsArray && method.DeclaringType == type && !type.IsEnum), type.Name);
        }
    }

    [TestMethod]
    public async Task AdmissionRejectsUnsuitableFilesBeforeLaunch()
    {
        var launched = false;
        using var host = Host(hooks: new() { Launching = (_, _) => launched = true });
        async Task Reject(string path, SceneAnalysisClass expected, string code) => AssertFailed(await host.AnalyzeAsync(Request(path)), expected, code);

        string Raw(string text)
        {
            var path = NewPath();
            File.WriteAllText(path, text);
            return path;
        }

        var oversize = NewPath();
        using (var file = File.Create(oversize))
        {
            file.Write(WorkerProtocol.SessionHeader);
            file.SetLength(WorkerProtocol.MaximumInputBytes + 1);
        }

        await Reject(oversize, SceneAnalysisClass.TooLarge, "source-too-large");
        await Reject(Raw("<!-- dmx encoding keyvalues2 1 format sfm_session 20 -->\n"), SceneAnalysisClass.Unsupported, "source-header");
        await Reject(Raw("<!-- dmx encoding binary 5 format sfm_session 21 -->\n"), SceneAnalysisClass.Unsupported, "source-header");
        await Reject(Raw("<!-- dmx encoding binary 5 format sfm_session 20 -->"), SceneAnalysisClass.Unsupported, "source-header");
        await Reject(Raw("PK not a dmx"), SceneAnalysisClass.Unsupported, "source-header");
        await Reject(Raw(string.Empty), SceneAnalysisClass.Unsupported, "source-header");
        await Reject(NewPath(), SceneAnalysisClass.InputUnavailable, "source-open");
        await Reject(Path.GetTempPath(), SceneAnalysisClass.InputUnavailable, "source-open");
        var writing = Session("graph name=G01");
        using (File.Open(writing, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
        {
            await Reject(writing, SceneAnalysisClass.InputUnavailable, "source-open");
        }

        await Reject("NUL", SceneAnalysisClass.InputUnavailable, "source-not-a-file");
        await Reject(Raw("<!-- dmx encoding binary 5 format sfm_session 20 -->\r\n"), SceneAnalysisClass.Unsupported, "source-header");
        Assert.IsFalse(launched, "A rejected file must not start a worker.");
        File.SetAttributes(writing, FileAttributes.ReadOnly);
        Assert.AreEqual(SceneAnalysisClass.Accepted, (await host.AnalyzeAsync(Request(writing))).Class, "Read-only files are ordinary input.");
        File.SetAttributes(writing, FileAttributes.Normal);
        Assert.AreEqual(SceneAnalysisClass.Accepted, (await host.AnalyzeAsync(Request(writing))).Class);
    }

    [TestMethod]
    public async Task InputOfExactlyTheLimitIsTransferred()
    {
        var path = Session("graph name=G01");
        using (var file = File.Open(path, FileMode.Open))
        {
            file.SetLength(WorkerProtocol.MaximumInputBytes);
        }

        using var host = Host();
        var outcome = await host.AnalyzeAsync(Request(path));
        Assert.AreEqual(SceneAnalysisClass.Accepted, outcome.Class, outcome.Code);
        Assert.AreEqual(WorkerProtocol.MaximumInputBytes, outcome.Snapshot!.Input.Length);
        Report("input 256 MiB", outcome);
    }

    [TestMethod]
    public async Task MissingOrBlockedWorkerIsAnInstallationProblem()
    {
        var folder = Directory.CreateDirectory(NewPath()).FullName;
        async Task Install(string worker, string codePrefix)
        {
            using var host = Host(worker: worker);
            var outcome = await host.AnalyzeAsync(Request(Session("graph name=G01")));
            AssertFailed(outcome, SceneAnalysisClass.InstallationProblem);
            StringAssert.StartsWith(outcome.Code, codePrefix);
        }

        await Install(Path.Combine(folder, "absent.exe"), "worker-missing");
        var broken = Path.Combine(folder, "broken.exe");
        File.WriteAllText(broken, "not a program");
        await Install(broken, "worker-start-");

        var locked = Path.Combine(folder, "locked.exe");
        File.Copy(FixtureWorker, locked);
        using (File.Open(locked, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await Install(locked, "worker-start-");
        }

        var incomplete = Path.Combine(folder, Path.GetFileName(FixtureWorker));
        File.Copy(FixtureWorker, incomplete); // its managed files are missing
        await Install(incomplete, "worker-startup-");
    }

    /// <summary>E6 §7.6: a reserved status cannot excuse output that already contradicts the input.</summary>
    [TestMethod]
    [DataRow("digits=64 input=read code=1397768705", SceneAnalysisClass.InternalFailure, "input-identity", DisplayName = "wrong hash reported first, host hash later, memory status")]
    [DataRow("digits=64 input=read code=1397768706", SceneAnalysisClass.InternalFailure, "input-identity", DisplayName = "wrong hash reported first, host hash later, damaged status")]
    [DataRow("digits=1 lengthError=1 input=read code=1397768705", SceneAnalysisClass.InternalFailure, "input-identity", DisplayName = "wrong length, memory status")]
    [DataRow("digits=0 lengthError=1 input=leave code=1397768705", SceneAnalysisClass.InternalFailure, "input-identity", DisplayName = "wrong length, input never completed")]
    [DataRow("digits=0 input=read code=1397768705", SceneAnalysisClass.MemoryExhausted, "worker-memory", DisplayName = "valid prefix, memory status")]
    [DataRow("digits=0 input=read code=1397768706", SceneAnalysisClass.Damaged, "worker-damaged-document", DisplayName = "valid prefix, damaged status, complete input")]
    [DataRow("digits=64 input=leave code=1397768705", SceneAnalysisClass.MemoryExhausted, "worker-memory", DisplayName = "hash that can never be checked, memory status")]
    [DataRow("digits=64 input=leave code=1397768706", SceneAnalysisClass.InternalFailure, "damaged-before-input-complete", DisplayName = "hash that can never be checked, damaged status")]
    public async Task IncompleteIdentityIsJudgedOnSettledEvidence(string scenario, SceneAnalysisClass expected, string code)
    {
        using var host = Host();
        AssertFailed(await host.AnalyzeAsync(Request(Session($"early-result {scenario}", padding: 32 * 1024 * 1024))), expected, code);
        await AssertRecovers(host);
    }

    [TestMethod]
    public async Task HostHashKnownFirstStillFindsTheContradiction()
    {
        // The worker reads everything before it reports, so the host's hash is always there first.
        const string prefix = "{\"schemaVersion\":1,\"workerBuild\":\"fixture-worker/1\",\"ruleset\":\"fixture-ruleset/1\",\"input\":{\"length\":@LEN@,\"sha256\":\"0000";
        AssertFailed(
            await Run($"template send=R exit=1397768705 truncate={18 + 5 + prefix.Length - 2}", System.Text.Encoding.ASCII.GetBytes(prefix + new string('x', 100))),
            SceneAnalysisClass.InternalFailure, "input-identity");
    }

    [TestMethod]
    public async Task ProductionWorkerIsPresentButDecodesNothing()
    {
        using var host = Host(worker: ProductionWorker, expected: WorkerExpectation.Bundled);
        var outcome = await host.AnalyzeAsync(Request(Session("anything")));
        AssertFailed(outcome, SceneAnalysisClass.InternalFailure, "worker-exit-53504210");
        StringAssert.Contains(outcome.WorkerDiagnostics, "Session decoding is not implemented. Parser present: Datamodel.NET 1.2.0.0.");
    }

    [TestMethod]
    public async Task HostProcessCannotLoadTheParser()
    {
        using var probe = StartProbe(ProductionWorker, Session("anything"));
        var output = await probe.StandardOutput.ReadToEndAsync();
        StringAssert.Contains(output, "OUTCOME InternalFailure worker-exit-53504210");
        foreach (var name in new[] { "Datamodel.NET", "KeyValues2", "ElementFactoryGenerator" })
        {
            StringAssert.Contains(output, $"UNAVAILABLE {name}");
        }

        Assert.IsFalse(output[output.IndexOf("ASSEMBLIES", StringComparison.Ordinal)..].Contains("Datamodel", StringComparison.Ordinal), output);
    }

    [TestMethod]
    public async Task WorkerGetsOnlyTheProtocolTokenAndASmallEnvironment()
    {
        var text = (await Run("environment")).WorkerDiagnostics;
        StringAssert.Contains(text, $"ARGS {WorkerProtocol.CommandToken}");
        string[] allowed =
        [
            "SystemRoot", "SystemDrive", "windir", "TEMP", "TMP", "ProgramFiles", "ProgramW6432", "NUMBER_OF_PROCESSORS", "PROCESSOR_ARCHITECTURE",
            "DOTNET_DISABLE_GUI_ERRORS", "DOTNET_EnableDiagnostics", "DOTNET_DbgEnableMiniDump"
        ];
        foreach (var name in text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Where(line => !line.StartsWith("ARGS", StringComparison.Ordinal)))
        {
            Assert.IsTrue(allowed.Contains(name, StringComparer.OrdinalIgnoreCase), name);
        }

        StringAssert.Contains((await Run("spawn")).WorkerDiagnostics, "blocked:");
    }

    private static Process StartProbe(string worker, string session)
    {
        var start = new ProcessStartInfo(HostProbe) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
        start.ArgumentList.Add(worker);
        start.ArgumentList.Add(session);
        return Process.Start(start)!;
    }

    private static void AssertConfirmed(SceneAnalysisOutcome outcome)
    {
        var duration = outcome.Metrics.TerminationConfirmed - outcome.Metrics.TerminationIssued;
        Assert.IsTrue(duration <= ConfirmLimit, $"{duration}");
    }

    private void Report(string name, SceneAnalysisOutcome outcome)
    {
        var m = outcome.Metrics;
        TestContext.WriteLine($"MEASURE {name}: elapsed-ms={m.Elapsed.TotalMilliseconds:F0} launched-ms={m.Launched?.TotalMilliseconds:F0} input-sent-ms={m.InputSent?.TotalMilliseconds:F0} "
            + $"termination-ms={(m.TerminationConfirmed - m.TerminationIssued)?.TotalMilliseconds:F1} worker-peak-commit={m.WorkerPeakCommitBytes}");
    }
}
