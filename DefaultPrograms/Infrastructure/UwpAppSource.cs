using DefaultPrograms.Core;

namespace DefaultPrograms.Infrastructure;

/// <summary>UWP (Store) apps. The app's Id is its package family name.</summary>
internal sealed class UwpAppSource : IAppSource {
    // Hidden by package family name (the same in every Windows language) and, as before, by English display name.
    private static readonly HashSet<string> HiddenFamilyNames = new() {
        "c5e2524a-ea46-4f67-841f-6a9465d9d515_cw5n1h2txyewy", // File Explorer
        "Microsoft.WebMediaExtensions_8wekyb3d8bbwe",
    };
    private static readonly HashSet<string> HiddenDisplayNames = new() { "File Explorer", "Web Media Extensions" };

    // the manifests are read once, in the background; installing an app while running is picked up on the next start
    private readonly Lazy<Task<IReadOnlyList<UwpPackage>>> packages;

    public UwpAppSource(IUwpPackageReader reader, IBackgroundExecutor executor) {
        packages = new Lazy<Task<IReadOnlyList<UwpPackage>>>(() => executor.RunAsync(() => reader.ReadAll()));
    }

    public AppKind Kind => AppKind.Uwp;

    public async Task<IReadOnlyList<AppEntry>> GetAppsAsync() =>
        (await packages.Value)
            .Where(package => (package.FileTypes.Count > 0 || package.Protocols.Count > 0) && !IsHidden(package))
            .DistinctBy(package => package.FamilyName)
            .Select(ToEntry)
            .ToList();

    public async Task<IReadOnlyList<AssociationAssignment>> GetAssignmentsAsync(AppEntry app) {
        UwpPackage? package = (await packages.Value).FirstOrDefault(p => p.FamilyName == app.Id);
        if (package == null)
            return Array.Empty<AssociationAssignment>();

        return package.ProgIds
            .Select(pair => new AssociationAssignment(pair.Key, pair.Value))
            .ToList();
    }

    private static bool IsHidden(UwpPackage package) =>
        HiddenFamilyNames.Contains(package.FamilyName) || HiddenDisplayNames.Contains(package.DisplayName);

    private static AppEntry ToEntry(UwpPackage package) =>
        new(AppNamePolicy.Normalize(package.DisplayName), AppKind.Uwp, package.FamilyName, package.Description);
}
