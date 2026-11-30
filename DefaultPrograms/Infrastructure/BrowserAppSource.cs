using System.Collections.ObjectModel;
using DefaultPrograms.Core;
using MintPlayer.BrowserDialog;
using MintPlayer.PlatformBrowser;

namespace DefaultPrograms.Infrastructure;

/// <summary>Installed web browsers. The app's Id is the browser name.</summary>
internal sealed class BrowserAppSource : IAppSource {
    // browsers are discovered once, on first use, off the UI thread
    private readonly Lazy<Task<ReadOnlyCollection<Browser>>> browsers =
        new(() => Task.Run(() => PlatformBrowser.GetInstalledBrowsers()));

    public AppKind Kind => AppKind.Browser;

    public async Task<IReadOnlyList<AppEntry>> GetAppsAsync() =>
        (await browsers.Value).Select(browser => new AppEntry(browser.Name, AppKind.Browser, browser.Name)).ToList();

    public async Task<IReadOnlyList<AssociationAssignment>> GetAssignmentsAsync(AppEntry app) {
        Browser? browser = (await browsers.Value).FirstOrDefault(b => b.Name.Equals(app.Id));
        var assignments = new List<AssociationAssignment>();
        if (browser == null)
            return assignments;

        foreach (string protocol in browser.UrlAssociations.Keys)
            assignments.Add(new AssociationAssignment(protocol, browser.UrlAssociations[protocol].ToString() ?? string.Empty));
        foreach (string extension in browser.FileAssociations.Keys)
            assignments.Add(new AssociationAssignment(extension, browser.FileAssociations[extension].ToString() ?? string.Empty));
        return assignments;
    }
}
