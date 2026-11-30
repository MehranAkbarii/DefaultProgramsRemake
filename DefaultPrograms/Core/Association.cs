namespace DefaultPrograms.Core;

public enum AssociationKind {
    Extension,
    Protocol,
}

/// <summary>A file extension (".txt") or URL protocol ("mailto") with the app that currently opens it.</summary>
/// <param name="CurrentProgId">ProgID Windows currently uses for it; empty when unknown.</param>
public sealed record Association(string Name, string Description, string CurrentDefault, string CurrentProgId = "") {
    public AssociationKind Kind => KindOf(Name);

    public static AssociationKind KindOf(string name) =>
        name.StartsWith('.') ? AssociationKind.Extension : AssociationKind.Protocol;

    /// <summary>Entries that are not real associations: blanks and the "*" wildcard.</summary>
    public static bool IsDisplayable(string? name) =>
        !string.IsNullOrEmpty(name) && name != "*";
}
