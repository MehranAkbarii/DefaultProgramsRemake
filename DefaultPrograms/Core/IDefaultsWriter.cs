namespace DefaultPrograms.Core;

/// <summary>Writes default apps.</summary>
public interface IDefaultsWriter {
    /// <summary>
    /// Removes the user's choice for each assignment, so the app is no longer the default the user picked.
    /// Windows then uses its own default for the extension or protocol.
    /// </summary>
    Task<SetDefaultsResult> UnsetAsync(
        IReadOnlyList<AssociationAssignment> assignments,
        IProgress<(int Done, int Total)>? progress,
        CancellationToken cancellationToken);

    /// <param name="progress">Reports (done, total) after each assignment.</param>
    Task<SetDefaultsResult> SetAsync(
        IReadOnlyList<AssociationAssignment> assignments,
        IProgress<(int Done, int Total)>? progress,
        CancellationToken cancellationToken);
}
