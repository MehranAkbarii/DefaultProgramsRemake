using System.Collections;
using DefaultPrograms.Core;
using FileAssociationLibrary;

namespace DefaultPrograms.Infrastructure;

/// <summary>Desktop programs listed under RegisteredApplications. The app's Id is its display name.</summary>
internal sealed class RegisteredProgramSource : IAppSource {
    private static readonly HashSet<string> HiddenPrograms = new() { "File Explorer", "Windows Search Explorer", "Microsoft Edge" };

    private readonly Lazy<Task<IReadOnlyList<RegisteredApplication>>> programs;

    public RegisteredProgramSource(IBackgroundExecutor executor) {
        programs = new(() => executor.RunAsync<IReadOnlyList<RegisteredApplication>>(() => FileAssociationManager.GetRegisteredApplications()));
    }

    public AppKind Kind => AppKind.Program;

    public async Task<IReadOnlyList<AppEntry>> GetAppsAsync() =>
        (await programs.Value)
            .Where(program => !IsHidden(program))
            .Select(ToEntry)
            .DistinctBy(entry => entry.Id)
            .ToList();

    public async Task<IReadOnlyList<AssociationAssignment>> GetAssignmentsAsync(AppEntry app) {
        RegisteredApplication? program = (await programs.Value).FirstOrDefault(p => p.DisplayName.Equals(app.Id));
        var assignments = new List<AssociationAssignment>();
        if (program == null)
            return assignments;

        foreach (DictionaryEntry entry in program.ProgIDs) {
            if (entry.Key is string name && entry.Value is string progId && progId.Length > 0)
                assignments.Add(new AssociationAssignment(name, progId));
        }
        return assignments;
    }

    // matched by registry value name too: the display name is localized
    private static bool IsHidden(RegisteredApplication program) =>
        HiddenPrograms.Contains(program.DisplayName) || HiddenPrograms.Contains(program.RegistryName);

    private static AppEntry ToEntry(RegisteredApplication program) =>
        new(AppNamePolicy.Normalize(program.DisplayName), AppKind.Program, program.DisplayName, program.DisplayDescription); // Id stays the raw name: it is how the program is found again
}
