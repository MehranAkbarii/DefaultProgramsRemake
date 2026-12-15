namespace DefaultPrograms.Core;

/// <summary>All apps of all sources behind a single entry point.</summary>
public interface IAppCatalog {
    /// <summary>Apps, one batch per source, delivered as each source finishes.</summary>
    IAsyncEnumerable<IReadOnlyList<AppEntry>> GetAppsAsync();

    Task<IReadOnlyList<AssociationAssignment>> GetAssignmentsAsync(AppEntry app);
}
