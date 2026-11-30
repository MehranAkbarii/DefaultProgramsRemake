namespace DefaultPrograms.Core;

/// <summary>"Make <see cref="ProgId"/> the handler of <see cref="Name"/>" (an extension or a protocol).</summary>
public sealed record AssociationAssignment(string Name, string ProgId);

/// <summary>An assignment of an app together with what Windows currently does for that association.</summary>
/// <param name="IsDefault">The app is already the default for it.</param>
public sealed record AssociationState(
    string Name,
    string ProgId,
    string Description,
    string CurrentDefault,
    bool IsDefault);

/// <summary>Everything an app could be the default for.</summary>
public sealed record AppDefaults(AppEntry App, IReadOnlyList<AssociationState> States) {
    public int Total => States.Count;
    public int Controlled => States.Count(state => state.IsDefault);
}

public sealed record SetDefaultsResult(int Succeeded, IReadOnlyList<string> Failed);
