using System.Diagnostics;

namespace SfmPackageBuilder.Scene.Hosting;

/// <summary>
/// Owns everything one analysis has acquired: source file, worker, job, pipes, pumps and event monitor. Each is
/// released once, and only when nothing can still be using it, however long that takes.
/// </summary>
internal sealed class AnalysisSession(AnalysisRecord record, SourceFile source, SceneAnalysisTestHooks? hooks)
{
    private static readonly TimeSpan FastPolling = TimeSpan.FromSeconds(3);
    private readonly TaskCompletionSource workerGone = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Lock gate = new();
    private Task? settled;

    public SourceFile Source => source;
    public WorkerProcess? Worker { get; set; }
    public StreamPumps? Pumps { get; set; }

    /// <summary>Completes when the process has exited and its job is empty.</summary>
    public Task WorkerGone => workerGone.Task;
    public bool IsSettled => settled is { IsCompletedSuccessfully: true };

    // Set before WorkerGone completes.
    public int? ExitCode { get; private set; }
    public long? PeakCommitBytes { get; private set; }
    public long? GoneTimestamp { get; private set; }

    // Set before the retirement task completes.
    public long? SourceReleasedTimestamp { get; private set; }
    public long? SettledTimestamp { get; private set; }

    /// <summary>
    /// Starts, once, the supervision that ends this analysis. The task finishes only when every resource is
    /// released; callers decide how long to wait for it, and it continues without them.
    /// </summary>
    public Task RetireAsync()
    {
        lock (gate)
        {
            return settled ??= Task.Run(SettleAsync);
        }
    }

    private async Task SettleAsync()
    {
        var started = Stopwatch.GetTimestamp();
        while (true)
        {
            if (record.Cause is not null)
            {
                source.CancelIo();
                if (GoneTimestamp is null)
                {
                    Worker?.Terminate();
                }
            }

            if (GoneTimestamp is null && (Worker?.IsGone ?? true) && (Worker is null || (hooks?.ConfirmTermination?.Invoke() ?? true)))
            {
                ExitCode = Worker?.ExitCode;
                PeakCommitBytes = Worker?.PeakCommitBytes;
                GoneTimestamp = Stopwatch.GetTimestamp();
                workerGone.SetResult();
            }

            if (SourceReleasedTimestamp is null && source.Acquisition.IsCompleted && (Pumps?.InputFinished ?? true))
            {
                _ = source.Acquisition.Exception; // observed: the recorded cause already decides the outcome
                source.Dispose();
                SourceReleasedTimestamp = Stopwatch.GetTimestamp();
            }

            if (GoneTimestamp is not null && SourceReleasedTimestamp is not null && (Pumps?.Finished ?? true))
            {
                break;
            }

            await Task.Delay(Stopwatch.GetElapsedTime(started) < FastPolling ? 5 : 25).ConfigureAwait(false);
        }

        if (Worker is not null)
        {
            await Worker.DrainEventsAsync().ConfigureAwait(false);
            record.Detach();
            Worker.Dispose();
        }

        SettledTimestamp = Stopwatch.GetTimestamp();
    }
}
