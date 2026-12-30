using System.Diagnostics;
using SfmPackageBuilder.Scene.Analysis;

namespace SfmPackageBuilder.Scene.Hosting;

/// <summary>
/// The single authoritative record for one analysis (E6 §8.1). The first cause wins and is recorded before
/// the worker is terminated. Finalizing and recording a cause exclude each other.
/// </summary>
internal sealed class AnalysisRecord
{
    private readonly Lock gate = new();
    private readonly CancellationTokenSource abort = new();
    private Task aborting = Task.CompletedTask;
    private WorkerProcess? worker;
    private bool closed;

    public AnalysisRecord() => Aborted = abort.Token;

    /// <summary>The outcome class of the first recorded cause, or null while there is none.</summary>
    public SceneAnalysisClass? Cause { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public long? CauseTimestamp { get; private set; }
    public long? TerminationTimestamp { get; private set; }

    /// <summary>Signalled after a cause is recorded and termination has been issued.</summary>
    public CancellationToken Aborted { get; }

    /// <summary>Safe at any time, from any thread. Never waits and never runs other code while it holds the lock.</summary>
    public bool Record(SceneAnalysisClass cause, string code)
    {
        lock (gate)
        {
            if (Cause is not null || closed)
            {
                return false;
            }

            Code = code;
            CauseTimestamp = Stopwatch.GetTimestamp();
            Cause = cause;
            Terminate();

            // Asynchronous: callbacks run on the thread pool, never here. Issued inside the lock so that Retire sees it.
            aborting = abort.CancelAsync();
            return true;
        }
    }

    /// <summary>Makes the worker terminable. If a cause already exists, the worker is ended here.</summary>
    public void Attach(WorkerProcess process)
    {
        lock (gate)
        {
            worker = process;
            if (Cause is not null)
            {
                Terminate();
            }
        }
    }

    /// <summary>Call before the worker's handles are closed.</summary>
    public void Detach()
    {
        lock (gate)
        {
            worker = null;
        }
    }

    public bool TryFinalize()
    {
        lock (gate)
        {
            if (Cause is not null)
            {
                return false;
            }

            closed = true;
            return true;
        }
    }

    /// <summary>Call when nothing waits on <see cref="Aborted"/> any more. Later causes are ignored.</summary>
    public async Task RetireAsync()
    {
        Task pending;
        lock (gate)
        {
            closed = true;
            pending = aborting;
        }

        await pending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        abort.Dispose();
    }

    private void Terminate()
    {
        if (worker is not null)
        {
            TerminationTimestamp ??= Stopwatch.GetTimestamp();
            worker.Terminate();
        }
    }
}
