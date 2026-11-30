namespace DefaultPrograms.Core;

/// <summary>
/// One family of apps (UWP packages, registered desktop programs, browsers). A source owns everything that
/// is specific to its family: listing the apps and knowing what each one can be the default for.
/// </summary>
public interface IAppSource {
    AppKind Kind { get; }

    Task<IReadOnlyList<AppEntry>> GetAppsAsync();

    /// <summary>Every extension and protocol the app can handle, each with the ProgID that makes it the handler.</summary>
    Task<IReadOnlyList<AssociationAssignment>> GetAssignmentsAsync(AppEntry app);
}
