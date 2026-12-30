namespace SfmPackageBuilder.Scene.Analysis;

public enum SceneAnalysisPhase { Checking, Transferring, Decoding, Traversing, Validating, Stopping }

public enum SceneAnalysisClass
{
    Accepted, Unsupported, TooLarge, MemoryExhausted, TooSlow, Damaged, InternalFailure,
    InstallationProblem, InputUnavailable, TerminationNotConfirmed, Cancelled
}

/// <summary>Measurements for Details and qualification. Null means the phase was not reached.</summary>
public sealed record SceneAnalysisMetrics
{
    public TimeSpan Elapsed { get; init; }
    public TimeSpan? Launched { get; init; }
    public TimeSpan? InputSent { get; init; }
    public TimeSpan? ResultValidated { get; init; }

    /// <summary>When cancellation, the deadline or a failure was recorded.</summary>
    public TimeSpan? CauseRecorded { get; init; }
    public TimeSpan? TerminationIssued { get; init; }
    public TimeSpan? TerminationConfirmed { get; init; }

    /// <summary>When the session file was closed.</summary>
    public TimeSpan? SourceReleased { get; init; }
    public TimeSpan? CleanupCompleted { get; init; }

    /// <summary>Something this analysis used could not be released in time. New analyses are refused until it is.</summary>
    public bool CleanupOutstanding { get; init; }
    public long OutputBytes { get; init; }
    public long? WorkerPeakCommitBytes { get; init; }
    public int? WorkerExitCode { get; init; }
}

public sealed class SceneAnalysisOutcome
{
    internal SceneAnalysisOutcome(
        SceneAnalysisClass outcomeClass, string code, long revision, SceneAnalysisSnapshot? snapshot,
        SceneAnalysisMetrics metrics, string workerDiagnostics)
    {
        Class = outcomeClass;
        Code = code;
        Revision = revision;
        Snapshot = snapshot;
        Metrics = metrics;
        WorkerDiagnostics = workerDiagnostics;
    }

    public SceneAnalysisClass Class { get; }

    /// <summary>Internal code for Details. Not user-facing wording.</summary>
    public string Code { get; }

    public long Revision { get; }

    /// <summary>Present only when <see cref="Class"/> is <see cref="SceneAnalysisClass.Accepted"/>.</summary>
    public SceneAnalysisSnapshot? Snapshot { get; }

    public SceneAnalysisMetrics Metrics { get; }

    /// <summary>The retained part of the worker's stderr. Never evidence of completeness.</summary>
    public string WorkerDiagnostics { get; }

    /// <summary>E6 §8.1 wording. Only the memory message is final; the rest belongs to the Scene UX stage.</summary>
    public string UserMessage => Class switch
    {
        SceneAnalysisClass.Accepted => string.Empty,
        SceneAnalysisClass.Unsupported => "This file isn't a supported SFM session. Package Builder currently supports binary session files saved by SFM.",
        SceneAnalysisClass.TooLarge => "This scene is larger than Package Builder currently supports (256 MB).",
        SceneAnalysisClass.MemoryExhausted => "Scene analysis stopped because it ran out of memory. Package Builder limits scene analysis to 10 GiB. Your scene file was not changed.",
        SceneAnalysisClass.TooSlow => "Analysis took too long and was stopped. The scene may be too large for this computer right now.",
        SceneAnalysisClass.Damaged => "The scene file appears to be damaged or uses structures Package Builder can't read.",
        SceneAnalysisClass.InstallationProblem => "A required Package Builder component is missing or was blocked. Reinstall Package Builder or check security software.",
        SceneAnalysisClass.InputUnavailable => "The scene file changed or became unavailable during analysis. Save it and try again.",
        SceneAnalysisClass.TerminationNotConfirmed => "Analysis could not be stopped. Close and reopen Package Builder if this persists.",
        SceneAnalysisClass.Cancelled => "Analysis cancelled.",
        _ => "Scene analysis stopped unexpectedly. Your file was not changed."
    };
}
