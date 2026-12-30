namespace SfmPackageBuilder.Scene.Domain;

/// <summary>
/// The user's authored choices for one scene package. In memory only: there is no wire format until
/// Scene persistence is designed. Edits produce a new instance.
/// </summary>
public sealed record ScenePackageRecipe
{
    public ScenePackageRecipe(Guid recipeId, string sessionPath, string title = "")
    {
        if (recipeId == Guid.Empty)
        {
            throw new ArgumentException("A recipe needs a stable identity.", nameof(recipeId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(sessionPath);
        ArgumentNullException.ThrowIfNull(title);
        RecipeId = recipeId;
        SessionPath = Path.GetFullPath(sessionPath);
        Title = title;
    }

    public Guid RecipeId { get; }

    public string SessionPath { get; }

    public string Title { get; }

    public ScenePackageRecipe WithSession(string sessionPath) => new(RecipeId, sessionPath, Title);

    public ScenePackageRecipe WithTitle(string title) => new(RecipeId, SessionPath, title);
}
