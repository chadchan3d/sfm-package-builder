namespace SfmPackageBuilder.Scene.Hosting;

/// <summary>
/// Allows one analysis at a time in the whole application (E6 L13) and owns any cleanup that outlived its
/// caller. It is not tied to a host, so closing and reopening the Scene editor cannot bypass it.
/// </summary>
internal sealed class AnalysisLane
{
    private readonly SemaphoreSlim turn = new(1, 1); // lives as long as the application
    private readonly Lock gate = new();
    private AnalysisSession? outstanding;

    public static AnalysisLane Shared { get; } = new();

    /// <summary>
    /// Waits, cancellably, for a running analysis to end. Returns null when the caller may proceed and must call
    /// <see cref="Leave"/>. Otherwise returns the unfinished cleanup that blocks new work; the caller has not entered.
    /// </summary>
    public async Task<AnalysisSession?> EnterAsync(CancellationToken cancellationToken)
    {
        await turn.WaitAsync(cancellationToken).ConfigureAwait(false);
        AnalysisSession? blocking;
        lock (gate)
        {
            blocking = outstanding;
        }

        if (blocking is not null)
        {
            turn.Release();
        }

        return blocking;
    }

    /// <summary>Ends the caller's turn. If its cleanup has not finished, new work stays refused until it has.</summary>
    public void Leave(AnalysisSession session)
    {
        var unfinished = !session.IsSettled;
        if (unfinished)
        {
            lock (gate)
            {
                outstanding = session;
            }

            // Runs even if cleanup finished in the meantime. A cleanup that failed never unblocks.
            _ = session.RetireAsync().ContinueWith(_ => Clear(session), CancellationToken.None,
                TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
        }

        turn.Release();
    }

    private void Clear(AnalysisSession session)
    {
        lock (gate)
        {
            if (ReferenceEquals(outstanding, session))
            {
                outstanding = null;
            }
        }
    }
}
