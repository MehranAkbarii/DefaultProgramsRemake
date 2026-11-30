namespace DefaultPrograms.Core;

/// <summary>The two operations of the Set Default Programs page: see an app's defaults, make an app the default.</summary>
public interface IAppDefaultsService {
    Task<AppDefaults> GetAsync(AppEntry app, bool includeDetails, CancellationToken cancellationToken);

    /// <summary>Makes the app the default for the given states; the ones it already is the default for are skipped.</summary>
    Task<SetDefaultsResult> SetAsync(
        IEnumerable<AssociationState> states,
        IProgress<(int Done, int Total)>? progress,
        CancellationToken cancellationToken);

    /// <summary>
    /// Makes the app the default for the checked states it is not yet the default for, and removes it as the
    /// default of the unchecked states it currently is the default for. Everything else is left alone.
    /// </summary>
    Task<SetDefaultsResult> ApplyAsync(
        IEnumerable<AssociationState> checkedStates,
        IEnumerable<AssociationState> uncheckedStates,
        IProgress<(int Done, int Total)>? progress,
        CancellationToken cancellationToken);
}
