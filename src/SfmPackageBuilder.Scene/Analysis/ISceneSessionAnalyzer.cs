using SfmPackageBuilder.Scene.Domain;

namespace SfmPackageBuilder.Scene.Analysis;

/// <summary>
/// Analyzes one SFM session at a time. A new request replaces the one in progress. A request made through another
/// analyzer waits its turn and can be cancelled while waiting.
/// </summary>
public interface ISceneSessionAnalyzer
{
    Task<SceneAnalysisOutcome> AnalyzeAsync(
        SceneAnalysisRequest request,
        IProgress<SceneAnalysisPhase>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>True while no later request, or shutdown, has replaced the analysis that produced this outcome.</summary>
    bool IsCurrent(SceneAnalysisOutcome outcome);
}
