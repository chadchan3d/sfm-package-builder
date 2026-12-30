using System.Diagnostics;
using SfmPackageBuilder.Scene.Analysis;

namespace SfmPackageBuilder.Scene.Hosting;

/// <summary>Identity, progress and measurements of one analysis.</summary>
internal sealed class AnalysisRun(AnalysisRecord record, long revision, long started, IProgress<SceneAnalysisPhase>? progress)
{
    private long launched, inputSent, resultValidated, outputBytes;

    public AnalysisRecord Record => record;
    public long Revision => revision;
    public long Started => started;
    public AnalysisSession? Session { get; set; }
    public long OutputBytes { get => Volatile.Read(ref outputBytes); set => Volatile.Write(ref outputBytes, value); }

    public void MarkLaunched() => Volatile.Write(ref launched, Stopwatch.GetTimestamp());

    public void MarkInputSent() => Volatile.Write(ref inputSent, Stopwatch.GetTimestamp());

    public void MarkResultValidated() => Volatile.Write(ref resultValidated, Stopwatch.GetTimestamp());

    /// <summary>Runs the caller's code. Never call it while holding a lock.</summary>
    public void Report(SceneAnalysisPhase phase) => progress?.Report(phase);

    public SceneAnalysisOutcome Outcome(
        SceneAnalysisClass outcomeClass, string code, SceneAnalysisSnapshot? snapshot = null, bool cleanupOutstanding = false)
    {
        var gone = Session?.WorkerGone.IsCompletedSuccessfully == true;
        var settled = Session?.IsSettled == true;
        return new(outcomeClass, code, revision, snapshot, new SceneAnalysisMetrics
        {
            Elapsed = Stopwatch.GetElapsedTime(started),
            Launched = Since(Volatile.Read(ref launched)),
            InputSent = Since(Volatile.Read(ref inputSent)),
            ResultValidated = Since(Volatile.Read(ref resultValidated)),
            CauseRecorded = Since(record.CauseTimestamp),
            TerminationIssued = Since(record.TerminationTimestamp),
            TerminationConfirmed = gone && record.TerminationTimestamp is not null ? Since(Session!.GoneTimestamp) : null,
            SourceReleased = settled ? Since(Session!.SourceReleasedTimestamp) : null,
            CleanupCompleted = settled ? Since(Session!.SettledTimestamp) : null,
            CleanupOutstanding = cleanupOutstanding,
            OutputBytes = OutputBytes,
            WorkerPeakCommitBytes = gone ? Session!.PeakCommitBytes : null,
            WorkerExitCode = gone ? Session!.ExitCode : null
        }, Session?.Pumps?.Diagnostics ?? string.Empty);
    }

    private TimeSpan? Since(long? timestamp) => timestamp is null or 0 ? null : Stopwatch.GetElapsedTime(started, timestamp.Value);
}
