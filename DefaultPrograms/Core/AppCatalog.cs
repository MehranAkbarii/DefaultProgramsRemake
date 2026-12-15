using System.Diagnostics;

namespace DefaultPrograms.Core;

/// <summary>Routes requests to the <see cref="IAppSource"/> that owns an app.</summary>
public sealed class AppCatalog : IAppCatalog {
    private readonly IReadOnlyList<IAppSource> sources;

    public AppCatalog(IEnumerable<IAppSource> sources) {
        this.sources = sources.ToList();
    }

    public async IAsyncEnumerable<IReadOnlyList<AppEntry>> GetAppsAsync() {
        // the same app can be found by several sources (or twice by one): it is listed once, the first one found wins
        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (IAppSource source in sources) {
            IReadOnlyList<AppEntry> apps;
            try {
                apps = await source.GetAppsAsync();
            } catch (Exception ex) {
                // one failing source must not hide the apps of the others
                Trace.WriteLine($"{source.Kind} apps could not be loaded: {ex}");
                continue;
            }
            List<AppEntry> unique = apps
                .Where(app => !string.IsNullOrWhiteSpace(app.DisplayName) && listed.Add(app.DisplayName.Trim()))
                .ToList();
            yield return unique;
        }
    }

    public async Task<IReadOnlyList<AssociationAssignment>> GetAssignmentsAsync(AppEntry app) {
        IAppSource source = sources.FirstOrDefault(s => s.Kind == app.Kind)
            ?? throw new InvalidOperationException($"No app source is registered for {app.Kind} apps.");

        IReadOnlyList<AssociationAssignment> assignments = await source.GetAssignmentsAsync(app);
        return assignments
            .Where(assignment => Association.IsDisplayable(assignment.Name) && !string.IsNullOrEmpty(assignment.ProgId))
            .DistinctBy(assignment => assignment.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
