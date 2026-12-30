using System.Diagnostics;
using SfmPackageBuilder.Scene.Analysis;
using SfmPackageBuilder.Scene.Domain;
using SfmPackageBuilder.Scene.Protocol;

namespace SfmPackageBuilder.Scene.Hosting;

/// <summary>E6 §3 limits. Only qualification tests use other values.</summary>
internal sealed record SceneAnalysisLimits
{
    public long WorkerMemoryBytes { get; init; } = 10_737_418_240;
    public TimeSpan Deadline { get; init; } = TimeSpan.FromSeconds(65);
    public TimeSpan TerminationIssue { get; init; } = TimeSpan.FromMilliseconds(250);
    public TimeSpan TerminationConfirmation { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>E6 §5.6: how long the host waits for the worker's own exit after a pipe closes early.</summary>
    public TimeSpan EarlyClosure { get; init; } = TimeSpan.FromSeconds(2);
}

/// <summary>The points at which a launch can be interrupted with some resources already acquired.</summary>
internal enum LaunchStep { JobReady, MonitorStarted, ProcessCreated, Contained, PumpsStarted, Resumed }

/// <summary>Seams for observation and for faults that cannot be produced from outside. Always null in the application.</summary>
internal sealed record SceneAnalysisTestHooks
{
    public IReadOnlyDictionary<string, string>? WorkerEnvironment { get; init; }
    public Action? BeforeAdmission { get; init; }
    public Action? SourceOpened { get; init; }
    public SourceRead? ReadSource { get; init; }
    public Action? AfterAdmission { get; init; }
    public Action<LaunchStep, WorkerProcess>? Launching { get; init; }
    public Action<long>? BeforeSourceRead { get; init; }
    public Action<long>? OutputReceived { get; init; }
    public Action? PipeClosedEarly { get; init; }
    public Func<byte[], byte[]>? RewriteTrailer { get; init; }
    public bool OmitTrailer { get; init; }

    /// <summary>Returns false to withhold confirmation that the worker has ended.</summary>
    public Func<bool>? ConfirmTermination { get; init; }
    public Action? BeforeFinalize { get; init; }
    public Action? AfterFinalize { get; init; }
}

/// <summary>
/// Runs at most one disposable worker at a time (E6). It has no in-process fallback and never loads the
/// DMX parser.
/// </summary>
public sealed class SceneAnalysisHost : ISceneSessionAnalyzer, IDisposable
{
    private readonly string workerPath;
    private readonly WorkerExpectation expected;
    private readonly SceneAnalysisLimits limits;
    private readonly SceneAnalysisTestHooks? hooks;
    private readonly AnalysisLane lane = AnalysisLane.Shared;
    private readonly Lock gate = new();
    private AnalysisRecord? active;
    private long revision;
    private bool disposed;

    public SceneAnalysisHost()
        : this(Path.Combine(AppContext.BaseDirectory, WorkerProtocol.WorkerFileName), WorkerExpectation.Bundled, new SceneAnalysisLimits(), null)
    {
    }

    internal SceneAnalysisHost(string workerPath, WorkerExpectation expected, SceneAnalysisLimits limits, SceneAnalysisTestHooks? hooks)
    {
        this.workerPath = workerPath;
        this.expected = expected;
        this.limits = limits;
        this.hooks = hooks;
    }

    public Task<SceneAnalysisOutcome> AnalyzeAsync(
        SceneAnalysisRequest request, IProgress<SceneAnalysisPhase>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var started = Stopwatch.GetTimestamp(); // L8 starts here, before any file access.
        var record = new AnalysisRecord();
        long current;
        AnalysisRecord? replaced;
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            current = ++revision;
            replaced = active;
            active = record;
        }

        replaced?.Record(SceneAnalysisClass.Cancelled, "replaced");
        return Task.Run(() => RunAsync(new AnalysisRun(record, current, started, progress), request.Recipe.SessionPath, cancellationToken));
    }

    public bool IsCurrent(SceneAnalysisOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        lock (gate)
        {
            return outcome.Revision == revision;
        }
    }

    /// <summary>
    /// Host shutdown: ends any running analysis as a cancellation. It never waits, so it is safe on a UI thread
    /// and inside a progress callback. Cleanup continues in <see cref="AnalysisLane"/>.
    /// </summary>
    public void Dispose()
    {
        AnalysisRecord? running;
        lock (gate)
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            revision++; // a finished but undelivered result is no longer current
            running = active;
            active = null;
        }

        running?.Record(SceneAnalysisClass.Cancelled, "host-shutdown");
    }

    private async Task<SceneAnalysisOutcome> RunAsync(AnalysisRun run, string sessionPath, CancellationToken cancellationToken)
    {
        // Neither callback is waited for at the end: once the record is retired it ignores them.
        var record = run.Record;
        var cancellation = cancellationToken.UnsafeRegister(_ => record.Record(SceneAnalysisClass.Cancelled, "user-cancel"), null);
        var deadline = new Timer(_ => record.Record(SceneAnalysisClass.TooSlow, "deadline"), null, Left(run.Started, limits.Deadline), Timeout.InfiniteTimeSpan);
        AnalysisSession? session = null;
        try
        {
            if (await lane.EnterAsync(record.Aborted).ConfigureAwait(false) is { } blocking)
            {
                return blocking.WorkerGone.IsCompletedSuccessfully
                    ? run.Outcome(SceneAnalysisClass.InternalFailure, "blocked-by-previous-cleanup")
                    : run.Outcome(SceneAnalysisClass.TerminationNotConfirmed, "blocked-by-previous-worker");
            }

            run.Session = session = new AnalysisSession(record, new SourceFile(sessionPath, hooks), hooks);
            var outcome = await AnalyzeOneAsync(run, session).ConfigureAwait(false);
            hooks?.AfterFinalize?.Invoke();
            lock (gate)
            {
                // A cancel, replacement or shutdown during handoff still discards the snapshot.
                return outcome.Snapshot is not null && (cancellationToken.IsCancellationRequested || run.Revision != revision)
                    ? run.Outcome(SceneAnalysisClass.Cancelled, "cancelled-during-handoff")
                    : outcome;
            }
        }
        catch (OperationCanceledException) when (session is null && record.Cause is { } cause)
        {
            return run.Outcome(cause, record.Code); // cancelled while waiting for its turn
        }
        finally
        {
            cancellation.Unregister();
            deadline.Dispose();
            lock (gate)
            {
                if (ReferenceEquals(active, record))
                {
                    active = null;
                }
            }

            if (session is null)
            {
                _ = record.RetireAsync();
            }
            else
            {
                lane.Leave(session);
                _ = session.RetireAsync().ContinueWith(_ => record.RetireAsync(), TaskScheduler.Default);
            }
        }
    }

    private async Task<SceneAnalysisOutcome> AnalyzeOneAsync(AnalysisRun run, AnalysisSession session)
    {
        var record = run.Record;
        try
        {
            await ExecuteAsync(run, session).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (record.Cause is not null)
        {
            // The recorded cause decides.
        }
        catch (AdmissionException exception)
        {
            record.Record(exception.Class, exception.Code);
        }
        catch (WorkerLaunchException exception)
        {
            record.Record(SceneAnalysisClass.InstallationProblem, exception.Code);
        }
        catch (Exception exception)
        {
            // A host fault is contained as a failed analysis.
            record.Record(SceneAnalysisClass.InternalFailure, $"host-{exception.GetType().Name}");
        }

        return await ConcludeAsync(run, session).ConfigureAwait(false);
    }

    /// <summary>Runs the analysis until the worker exits or a cause is recorded. Releases nothing.</summary>
    private async Task ExecuteAsync(AnalysisRun run, AnalysisSession session)
    {
        var record = run.Record;
        run.Report(SceneAnalysisPhase.Checking);
        hooks?.BeforeAdmission?.Invoke();
        record.Aborted.ThrowIfCancellationRequested();
        await session.Source.AcquireAsync().WaitAsync(record.Aborted).ConfigureAwait(false);
        hooks?.AfterAdmission?.Invoke();
        record.Aborted.ThrowIfCancellationRequested();
        if (!File.Exists(workerPath))
        {
            throw new WorkerLaunchException("worker-missing", 2);
        }

        var worker = session.Worker = new WorkerProcess();
        void Reached(LaunchStep step)
        {
            hooks?.Launching?.Invoke(step, worker);
            record.Aborted.ThrowIfCancellationRequested();
        }

        worker.Prepare(limits.WorkerMemoryBytes);
        Reached(LaunchStep.JobReady);
        worker.Monitor(() => record.Record(SceneAnalysisClass.MemoryExhausted, "job-memory-limit"));
        Reached(LaunchStep.MonitorStarted);
        worker.CreateSuspended(workerPath, hooks?.WorkerEnvironment);
        record.Attach(worker);
        Reached(LaunchStep.ProcessCreated);
        worker.VerifyContained();
        Reached(LaunchStep.Contained);
        run.MarkLaunched();
        var pumps = session.Pumps = new StreamPumps(run, session.Source, worker, expected, hooks);
        pumps.Start();
        Reached(LaunchStep.PumpsStarted);
        worker.Resume();
        Reached(LaunchStep.Resumed);

        long? closedEarly = null;
        while (!worker.HasExited && record.Cause is null)
        {
            if (closedEarly is null && pumps.ClosedEarly)
            {
                closedEarly = Stopwatch.GetTimestamp();
                hooks?.PipeClosedEarly?.Invoke();
            }

            if (closedEarly is { } since && Stopwatch.GetElapsedTime(since) >= limits.EarlyClosure)
            {
                record.Record(SceneAnalysisClass.InternalFailure, "early-pipe-closure");
                return;
            }

            await Task.Delay(5).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Every path ends here. Success needs a confirmed exit, finished pumps, drained job events and released
    /// resources. When something cannot be released in time, that is reported and stays owned by the lane.
    /// </summary>
    private async Task<SceneAnalysisOutcome> ConcludeAsync(AnalysisRun run, AnalysisSession session)
    {
        var record = run.Record;
        var settled = session.RetireAsync();
        if (record.Cause is not null)
        {
            try
            {
                run.Report(SceneAnalysisPhase.Stopping);
            }
            catch (Exception)
            {
                // The caller's progress code failed. The recorded cause stands and cleanup is already running.
            }
        }

        var issued = record.TerminationTimestamp ?? Stopwatch.GetTimestamp();
        await session.WorkerGone.WaitAsync(Left(issued, limits.TerminationConfirmation)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!session.WorkerGone.IsCompletedSuccessfully)
        {
            record.Record(SceneAnalysisClass.InternalFailure, "worker-not-ended");
            return run.Outcome(SceneAnalysisClass.TerminationNotConfirmed, "termination-unconfirmed", cleanupOutstanding: true);
        }

        // The worker is gone, so its pipes end. Validation may still be running, within L8.
        await settled.WaitAsync(record.Aborted).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (!settled.IsCompleted && record.CauseTimestamp is { } caused)
        {
            await settled.WaitAsync(Left(caused, limits.TerminationIssue + limits.TerminationConfirmation)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        if (!session.IsSettled)
        {
            // "Cancelled" would claim that the user's file is released. It may not be.
            return record.Cause is { } cause and not SceneAnalysisClass.Cancelled
                ? run.Outcome(cause, record.Code, cleanupOutstanding: true)
                : run.Outcome(SceneAnalysisClass.InternalFailure, "cleanup-outstanding", cleanupOutstanding: true);
        }

        return record.Cause is { } recorded ? run.Outcome(recorded, record.Code) : Classify(run, session.Pumps!, session.ExitCode!.Value);
    }

    private SceneAnalysisOutcome Classify(AnalysisRun run, StreamPumps pumps, int exitCode)
    {
        var record = run.Record;
        var tables = pumps.Result;
        if (tables is not null && exitCode == WorkerProtocol.ExitSuccess && pumps.InputDelivered)
        {
            hooks?.BeforeFinalize?.Invoke();
            var snapshot = new SceneAnalysisSnapshot(tables, expected, run.Revision);
            bool finalized;
            lock (gate)
            {
                finalized = run.Revision == revision && record.TryFinalize();
            }

            return finalized ? run.Outcome(SceneAnalysisClass.Accepted, "accepted", snapshot)
                : record.Cause is { } cause ? run.Outcome(cause, record.Code)
                : run.Outcome(SceneAnalysisClass.Cancelled, "replaced");
        }

        var (outcomeClass, code) = ClassifyExit(exitCode, tables is not null, pumps.InputDelivered, run.OutputBytes);
        return record.TryFinalize() ? run.Outcome(outcomeClass, code) : run.Outcome(record.Cause!.Value, record.Code);
    }

    /// <summary>E6 §8.1 step 4 and §7.6: the worker ended by itself and no cause was recorded.</summary>
    internal static (SceneAnalysisClass Class, string Code) ClassifyExit(int exitCode, bool completeOutput, bool inputDelivered, long outputBytes)
    {
        if (completeOutput)
        {
            return (SceneAnalysisClass.InternalFailure, exitCode == 0 ? "input-not-delivered" : "exit-after-result");
        }

        return exitCode switch
        {
            WorkerProtocol.ExitMemoryExhausted => (SceneAnalysisClass.MemoryExhausted, "worker-memory"),
            WorkerProtocol.ExitDamagedDocument when inputDelivered => (SceneAnalysisClass.Damaged, "worker-damaged-document"),
            WorkerProtocol.ExitDamagedDocument => (SceneAnalysisClass.InternalFailure, "damaged-before-input-complete"),
            WorkerProtocol.ExitInputFailure => (SceneAnalysisClass.InternalFailure, "worker-input"),
            WorkerProtocol.ExitSuccess => (SceneAnalysisClass.InternalFailure, "incomplete-output"),
            _ when outputBytes == 0 && IsStartupFailure(exitCode) => (SceneAnalysisClass.InstallationProblem, $"worker-startup-{exitCode:X8}"),
            _ => (SceneAnalysisClass.InternalFailure, $"worker-exit-{exitCode:X8}")
        };
    }

    /// <summary>
    /// The Windows loader or the .NET host could not start the worker: a file is missing, damaged or blocked.
    /// </summary>
    private static bool IsStartupFailure(int exitCode) => unchecked((uint)exitCode) is
        (>= 0x8000_8081 and <= 0x8000_80FF) // hostfxr and hostpolicy
        or 0xC000_0135 or 0xC000_0139 or 0xC000_0142 or 0xC000_007B; // missing DLL, entry point, DLL init, bad image

    private static TimeSpan Left(long since, TimeSpan limit)
    {
        var remaining = limit - Stopwatch.GetElapsedTime(since);
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }
}
