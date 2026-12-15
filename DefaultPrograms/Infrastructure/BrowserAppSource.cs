using DefaultPrograms.Core;

namespace DefaultPrograms.Infrastructure;

/// <summary>Installed web browsers. The app's Id is the browser name.</summary>
internal sealed class BrowserAppSource : IAppSource {
    // browsers are discovered once, on first use, off the UI thread
    private readonly Lazy<Task<IReadOnlyList<InstalledBrowser>>> browsers =
        new(() => Task.Run(() => InstalledBrowsers.Read()));

    public AppKind Kind => AppKind.Browser;

    public async Task<IReadOnlyList<AppEntry>> GetAppsAsync() =>
        (await browsers.Value).Select(browser => new AppEntry(browser.Name, AppKind.Browser, browser.Name)).ToList();

    public async Task<IReadOnlyList<AssociationAssignment>> GetAssignmentsAsync(AppEntry app) {
        InstalledBrowser? browser = (await browsers.Value).FirstOrDefault(b => b.Name.Equals(app.Id));
        var assignments = new List<AssociationAssignment>();
        if (browser == null)
            return assignments;

        foreach (KeyValuePair<string, string> protocol in browser.UrlAssociations)
            assignments.Add(new AssociationAssignment(protocol.Key, protocol.Value));
        foreach (KeyValuePair<string, string> extension in browser.FileAssociations)
            assignments.Add(new AssociationAssignment(extension.Key, extension.Value));
        return assignments;
    }
}
