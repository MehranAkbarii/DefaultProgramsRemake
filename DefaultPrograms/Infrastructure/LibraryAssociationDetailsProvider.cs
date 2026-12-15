using System.Diagnostics;
using DefaultPrograms.Core;
using FileAssociationLibrary;

namespace DefaultPrograms.Infrastructure;

/// <summary>Describes associations with the registry based FileAssociationLibrary.</summary>
internal sealed class LibraryAssociationDetailsProvider : IAssociationDetailsProvider {
    private readonly FileAssociationManager manager = new();
    private readonly IBackgroundExecutor executor;

    public LibraryAssociationDetailsProvider(IBackgroundExecutor executor) {
        this.executor = executor;
    }

    public Task<IReadOnlyList<Association>> DescribeAsync(IReadOnlyList<string> associationNames, bool includeDetails, CancellationToken cancellationToken) =>
        executor.RunAsync<IReadOnlyList<Association>>(() => {
            var associations = new List<Association>(associationNames.Count);
            foreach (string name in associationNames) {
                cancellationToken.ThrowIfCancellationRequested();
                associations.Add(DescribeSafely(name, includeDetails));
            }
            return associations;
        });

    /// <summary>One association that cannot be described must not hide the others.</summary>
    private Association DescribeSafely(string name, bool includeDetails) {
        try {
            return includeDetails ? Describe(name) : new Association(name, string.Empty, string.Empty, CurrentProgId(name));
        } catch (Exception ex) {
            Trace.WriteLine($"Could not describe {name}: {ex}");
            return new Association(name, string.Empty, string.Empty);
        }
    }

    private Association Describe(string name) {
        string progId = CurrentProgId(name);
        if (Association.KindOf(name) == AssociationKind.Extension) {
            return new Association(
                name,
                AppAssociation.getAssocDescriptionInfo(manager, name),
                Present(AppAssociation.GetDefaultHandler(manager, name)),
                progId);
        }

        return new Association(
            name,
            AppAssociation.getProtocolDiscription(name),
            Present(AppAssociation.getProtocolDefaultHandler(name)),
            progId);
    }

    private static string CurrentProgId(string name) =>
        AppAssociation.QueryEffectiveProgId(
            name,
            Association.KindOf(name) == AssociationKind.Extension ? AssociationType.FileExtension : AssociationType.UrlProtocol)
        ?? string.Empty;

    /// <summary>How a handler name is shown to the user.</summary>
    private static string Present(string handler) =>
        AppNamePolicy.Normalize(handler == "Notepad.exe" ? "Windows Notepad" : handler);
}
