namespace DefaultPrograms.Core;

public enum AppKind {
    Uwp,
    Browser,
    Program,
}

/// <summary>An app the user can inspect or choose as a default handler.</summary>
/// <param name="DisplayName">Name shown to the user.</param>
/// <param name="Kind">Which <see cref="IAppSource"/> owns the app.</param>
/// <param name="Id">Opaque identifier, meaningful only to the owning source (family name, display name, ...).</param>
/// <param name="Description">Short description of the app, may be empty.</param>
public sealed record AppEntry(string DisplayName, AppKind Kind, string Id, string Description = "");
