using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.Scene.Domain;
using SfmPackageBuilder.Scene.Hosting;
using SfmPackageBuilder.Scene.Protocol;

namespace SfmPackageBuilder.Scene.Tests;

/// <summary>Synthetic sessions and hosts. Every worker started here is watched for visible windows.</summary>
internal static class Harness
{
    public const string SyntheticMapRule = "synthetic.film-map";
    private static readonly string Root = Directory.CreateTempSubdirectory("spb-scene-").FullName;

    public static readonly WorkerExpectation Fixture =
        new("fixture-worker/1", "fixture-ruleset/1", new HashSet<string>(StringComparer.Ordinal) { SyntheticMapRule });

    public static string FixtureWorker => Helper("SfmPackageBuilder.Scene.FixtureWorker");
    public static string ProductionWorker => Helper("SfmPackageBuilder.SceneWorker");
    public static string HostProbe => Helper("SfmPackageBuilder.Scene.HostProbe");

    public static string Session(string scenario, ReadOnlySpan<byte> payload = default, long padding = 0)
    {
        var path = NewPath();
        using var file = File.Create(path);
        file.Write(WorkerProtocol.SessionHeader);
        file.Write(Encoding.UTF8.GetBytes(scenario + "\n"));
        file.Write(payload);
        if (padding > 0)
        {
            file.SetLength(file.Length + padding);
        }

        return path;
    }

    public static string NewPath() => Path.Combine(Root, $"{Guid.NewGuid():N}.dmx");

    public static SceneAnalysisRequest Request(string path) => new(new ScenePackageRecipe(Guid.NewGuid(), path));

    public static SceneAnalysisHost Host(SceneAnalysisLimits? limits = null, SceneAnalysisTestHooks? hooks = null, string? worker = null, WorkerExpectation? expected = null)
    {
        hooks ??= new SceneAnalysisTestHooks();
        var inner = hooks.Launching;
        hooks = hooks with
        {
            Launching = (step, process) =>
            {
                if (step == LaunchStep.ProcessCreated)
                {
                    TestRun.Observer.Watch(process.ProcessId, process.JobHandle);
                }

                inner?.Invoke(step, process);
            }
        };
        return new SceneAnalysisHost(worker ?? FixtureWorker, expected ?? Fixture, limits ?? new SceneAnalysisLimits(), hooks);
    }

    public static async Task<SceneAnalysisOutcome> Run(string scenario, byte[]? payload = null, SceneAnalysisLimits? limits = null, SceneAnalysisTestHooks? hooks = null)
    {
        using var host = Host(limits, hooks);
        return await host.AnalyzeAsync(Request(Session(scenario, payload)));
    }

    public static async Task<SceneAnalysisSnapshot> Accept(string scenario, byte[]? payload = null)
    {
        var outcome = await Run(scenario, payload);
        Assert.AreEqual(SceneAnalysisClass.Accepted, outcome.Class, $"{outcome.Code} {outcome.WorkerDiagnostics}");
        return outcome.Snapshot!;
    }

    public static void AssertFailed(SceneAnalysisOutcome outcome, SceneAnalysisClass expected, string? code = null)
    {
        Assert.AreEqual(expected, outcome.Class, $"{outcome.Code} {outcome.WorkerDiagnostics}");
        Assert.IsNull(outcome.Snapshot);
        Assert.AreNotEqual(string.Empty, outcome.UserMessage);
        if (code is not null)
        {
            Assert.AreEqual(code, outcome.Code);
        }
    }

    /// <summary>Runs one ordinary analysis, waiting out any cleanup an earlier step left behind.</summary>
    public static async Task AssertRecovers(SceneAnalysisHost? host = null)
    {
        using var own = host is null ? Host() : null;
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        SceneAnalysisOutcome outcome;
        do
        {
            outcome = await (host ?? own!).AnalyzeAsync(Request(Session("graph name=G01")));
        }
        while (outcome.Code.StartsWith("blocked-by", StringComparison.Ordinal) && System.Diagnostics.Stopwatch.GetElapsedTime(started) < TimeSpan.FromSeconds(5));
        Assert.AreEqual(SceneAnalysisClass.Accepted, outcome.Class, outcome.Code);
    }

    /// <summary>The first attempt must succeed: nothing may still hold the file.</summary>
    public static void AssertReleased(string path)
    {
        using var exclusive = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    }

    public static bool IsHeld(string path)
    {
        try
        {
            AssertReleased(path);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
    }

    public static bool IsRunning(int processId)
    {
        try
        {
            using var running = System.Diagnostics.Process.GetProcessById(processId);
            return !running.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public static void Cleanup() => Directory.Delete(Root, recursive: true);

    private static string Helper(string name) => typeof(Harness).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(item => item.Key == name).Value!;
}

/// <summary>Records phases on the reporting thread, as they happen.</summary>
internal sealed class Phases(Action<SceneAnalysisPhase>? inner = null) : IProgress<SceneAnalysisPhase>
{
    private readonly ConcurrentDictionary<SceneAnalysisPhase, TaskCompletionSource> reached = new();

    public SceneAnalysisPhase? Last { get; private set; }

    public Task Reached(SceneAnalysisPhase phase) => Source(phase).Task.WaitAsync(TimeSpan.FromSeconds(20));

    public void Report(SceneAnalysisPhase value)
    {
        Last = value;
        Source(value).TrySetResult();
        inner?.Invoke(value);
    }

    private TaskCompletionSource Source(SceneAnalysisPhase phase) =>
        reached.GetOrAdd(phase, _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));
}

[TestClass]
public static class TestRun
{
    /// <summary>Watches every worker any ordinary test starts. The positive controls use their own observers.</summary>
    internal static WindowObserver Observer { get; } = new(
        Path.GetFileName(Harness.FixtureWorker), Path.GetFileName(Harness.ProductionWorker));

    [AssemblyInitialize]
    public static void Start(TestContext context) => Observer.Start();

    /// <summary>HC-T9, automated part: applies to every worker any test started.</summary>
    [AssemblyCleanup]
    public static void Finish()
    {
        var violations = Observer.Finish();
        Console.WriteLine(Observer.Summary);
        Harness.Cleanup();
        Assert.AreEqual(0, violations.Length, string.Join("; ", violations));
    }
}
