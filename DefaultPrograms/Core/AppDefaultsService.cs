namespace DefaultPrograms.Core;

public sealed class AppDefaultsService : IAppDefaultsService {
    private readonly IAppCatalog catalog;
    private readonly IAssociationDetailsProvider details;
    private readonly IDefaultsWriter writer;

    public AppDefaultsService(IAppCatalog catalog, IAssociationDetailsProvider details, IDefaultsWriter writer) {
        this.catalog = catalog;
        this.details = details;
        this.writer = writer;
    }

    public async Task<AppDefaults> GetAsync(AppEntry app, bool includeDetails, CancellationToken cancellationToken) {
        IReadOnlyList<AssociationAssignment> assignments = await catalog.GetAssignmentsAsync(app);
        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<Association> described = await details.DescribeAsync(
            assignments.Select(assignment => assignment.Name).ToList(), includeDetails, cancellationToken);

        var states = new List<AssociationState>(assignments.Count);
        for (int i = 0; i < assignments.Count; i++) {
            bool isDefault = string.Equals(described[i].CurrentProgId, assignments[i].ProgId, StringComparison.OrdinalIgnoreCase);
            states.Add(new AssociationState(
                assignments[i].Name,
                assignments[i].ProgId,
                described[i].Description,
                described[i].CurrentDefault,
                isDefault));
        }
        return new AppDefaults(app, states);
    }

    public Task<SetDefaultsResult> SetAsync(
        IEnumerable<AssociationState> states,
        IProgress<(int Done, int Total)>? progress,
        CancellationToken cancellationToken) {
        List<AssociationAssignment> pending = states
            .Where(state => !state.IsDefault)
            .Select(state => new AssociationAssignment(state.Name, state.ProgId))
            .ToList();
        return writer.SetAsync(pending, progress, cancellationToken);
    }

    public async Task<SetDefaultsResult> ApplyAsync(
        IEnumerable<AssociationState> checkedStates,
        IEnumerable<AssociationState> uncheckedStates,
        IProgress<(int Done, int Total)>? progress,
        CancellationToken cancellationToken) {
        List<AssociationAssignment> toSet = checkedStates
            .Where(state => !state.IsDefault)
            .Select(state => new AssociationAssignment(state.Name, state.ProgId))
            .ToList();
        List<AssociationAssignment> toUnset = uncheckedStates
            .Where(state => state.IsDefault)
            .Select(state => new AssociationAssignment(state.Name, state.ProgId))
            .ToList();
        int total = toSet.Count + toUnset.Count;

        // one progress count over both steps
        IProgress<(int Done, int Total)>? setProgress = progress == null ? null
            : new Progress<(int Done, int Total)>(p => progress.Report((p.Done, total)));
        IProgress<(int Done, int Total)>? unsetProgress = progress == null ? null
            : new Progress<(int Done, int Total)>(p => progress.Report((toSet.Count + p.Done, total)));

        SetDefaultsResult set = await writer.SetAsync(toSet, setProgress, cancellationToken);
        SetDefaultsResult unset = await writer.UnsetAsync(toUnset, unsetProgress, cancellationToken);
        return new SetDefaultsResult(set.Succeeded + unset.Succeeded, set.Failed.Concat(unset.Failed).ToList());
    }
}
