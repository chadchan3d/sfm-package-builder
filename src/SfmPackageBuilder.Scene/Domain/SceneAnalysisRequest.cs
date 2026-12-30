namespace SfmPackageBuilder.Scene.Domain;

/// <summary>The recipe state one analysis answers. Later recipe edits do not change it.</summary>
public sealed record SceneAnalysisRequest
{
    public SceneAnalysisRequest(ScenePackageRecipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        Recipe = recipe;
    }

    public ScenePackageRecipe Recipe { get; }
}
