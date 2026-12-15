using System.Diagnostics;
using FileAssociationLibrary;
using Microsoft.Win32;

namespace DefaultPrograms.Infrastructure;

/// <summary>A web browser and what it declares it can handle: protocol / extension name to ProgID.</summary>
internal sealed record InstalledBrowser(
    string Name,
    IReadOnlyDictionary<string, string> UrlAssociations,
    IReadOnlyDictionary<string, string> FileAssociations);

/// <summary>
/// Finds the installed browsers. Replaces the MintPlayer.PlatformBrowser package, whose current versions
/// target .NET 8+ only; the logic is the same: HKLM/HKCU Clients\StartMenuInternet, plus the legacy Edge.
/// (Store apps are listed by <see cref="UwpAppSource"/>.)
/// </summary>
internal static class InstalledBrowsers {
    private const string SystemApps = @"C:\Windows\SystemApps\";

    public static IReadOnlyList<InstalledBrowser> Read() {
        var result = new List<InstalledBrowser>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        using RegistryKey? machine = Registry.LocalMachine.TryOpenSubKey(@"SOFTWARE\WOW6432Node\Clients\StartMenuInternet")
            ?? Registry.LocalMachine.TryOpenSubKey(@"SOFTWARE\Clients\StartMenuInternet");
        using RegistryKey? user = Registry.CurrentUser.TryOpenSubKey(@"SOFTWARE\WOW6432Node\Clients\StartMenuInternet")
            ?? Registry.CurrentUser.TryOpenSubKey(@"SOFTWARE\Clients\StartMenuInternet");

        // the user's own installation wins over the machine wide one
        foreach (RegistryKey? internetKey in new[] { user, machine }) {
            if (internetKey == null)
                continue;

            foreach (string keyName in internetKey.GetSubKeyNames()) {
                if (!seen.Add(keyName))
                    continue;
                try {
                    InstalledBrowser? browser = ReadBrowser(internetKey, keyName);
                    if (browser != null)
                        result.Add(browser);
                } catch (Exception ex) {
                    // a disconfigured browser must not hide the others
                    Trace.WriteLine($"Browser {keyName} skipped: {ex.Message}");
                }
            }
        }

        AddLegacyEdge(result);
        return result;
    }

    private static InstalledBrowser? ReadBrowser(RegistryKey internetKey, string keyName) {
        using RegistryKey? browserKey = internetKey.OpenSubKey(keyName);
        if (browserKey == null)
            return null;

        using RegistryKey? commandKey = browserKey.OpenSubKey(@"shell\open\command");
        string executable = (commandKey?.GetValue(null) as string ?? string.Empty).Trim('"');
        if (Path.GetExtension(executable) != ".exe")
            return null;

        // a browser without a file association list gets the usual web file types (only IE needs a ProgID format)
        string idFormat = keyName.Equals("IEXPLORE.EXE") ? "IE.AssocFile.{0}" : string.Empty;
        Dictionary<string, string> files = ReadValues(browserKey, @"Capabilities\FileAssociations") ?? DefaultFileAssociations(idFormat);
        Dictionary<string, string> urls = ReadValues(browserKey, @"Capabilities\URLAssociations") ?? new Dictionary<string, string>();

        return new InstalledBrowser(browserKey.GetValue(null) as string ?? string.Empty, urls, files);
    }

    private static Dictionary<string, string>? ReadValues(RegistryKey browserKey, string path) {
        using RegistryKey? key = browserKey.OpenSubKey(path);
        if (key == null)
            return null;

        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in key.GetValueNames())
            values[name] = key.GetValue(name)?.ToString() ?? string.Empty;
        return values;
    }

    private static Dictionary<string, string> DefaultFileAssociations(string idFormat) => new(StringComparer.OrdinalIgnoreCase) {
        { ".htm", string.Format(idFormat, "HTM") },
        { ".html", string.Format(idFormat, "HTML") },
        { ".pdf", string.Format(idFormat, "PDF") },
        { ".shtml", string.Format(idFormat, "SHTML") },
        { ".svg", string.Format(idFormat, "SVG") },
        { ".webp", string.Format(idFormat, "WEBP") },
        { ".xht", string.Format(idFormat, "XHT") },
        { ".xhtml", string.Format(idFormat, "XHTML") },
    };

    /// <summary>The old (EdgeHTML) Edge is not in the registry list; it is found in the system apps folder.</summary>
    private static void AddLegacyEdge(List<InstalledBrowser> result) {
        try {
            if (!Directory.Exists(SystemApps))
                return;

            string? folder = Directory.GetDirectories(SystemApps)
                .FirstOrDefault(d => d.StartsWith(SystemApps + "Microsoft.MicrosoftEdge_", StringComparison.Ordinal));
            if (folder == null || !File.Exists(Path.Combine(folder, "MicrosoftEdge.exe")))
                return;

            result.Add(new InstalledBrowser(
                "Microsoft Edge",
                new Dictionary<string, string>(),
                new Dictionary<string, string> {
                    { ".htm", "AppX4hxtad77fbk3jkkeerkrm0ze94wjf3s9" },
                    { ".html", "AppX4hxtad77fbk3jkkeerkrm0ze94wjf3s9" },
                    { ".pdf", "AppXd4nrz8ff68srnhf9t5a8sbjyar1cr723" },
                    { ".xml", "AppXcc58vyzkbjbs4ky0mxrmxf8278rk9b3t" },
                    { ".svg", "AppXde74bfzw9j31bzhcvsrxsyjnhhbq66cs" },
                }));
        } catch (Exception ex) {
            Trace.WriteLine($"Legacy Edge check failed: {ex.Message}");
        }
    }
}
