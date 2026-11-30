using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace FileAssociationLibrary;

// Extracting the program file from a registry command line.
public partial class FileAssociationManager {
    private const int SearchPathBufferSize = 1024;
    private const string AppPathsPath = @"Software\Microsoft\Windows\CurrentVersion\App Paths\";
    private static readonly char[] QuoteAndSpace = { ' ', '"' };

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint SearchPath(string? lpPath, string lpFileName, string? lpExtension, int nBufferLength, StringBuilder lpBuffer, out IntPtr lpFilePart);

    /// <summary>
    /// Returns the program path of a command line such as <c>"C:\App\app.exe" "%1"</c>.
    /// Launchers (rundll32, mmc, shell32.dll) are skipped; a bare file name is looked up on the search path.
    /// Returns null for empty commands and for the generic <c>"%1"</c> command.
    /// </summary>
    public static string? CleanExePath(string? command) {
        if (string.IsNullOrEmpty(command) || command.StartsWith("\"%1\"", StringComparison.Ordinal))
            return null;

        string systemDirectory = Environment.SystemDirectory;
        string rundll32Path = systemDirectory + @"\rundll32.exe";
        string mmcPath = systemDirectory + @"\mmc.exe";
        string shell32Path = systemDirectory + @"\shell32.dll";

        string path = Environment.ExpandEnvironmentVariables(command.Trim(QuoteAndSpace)).Replace(@"\\", @"\");
        path = RemoveLeadingPrefix(path, rundll32Path, "rundll32.exe", mmcPath, "mmc.exe").Trim(QuoteAndSpace);

        if (path.StartsWith(shell32Path, StringComparison.OrdinalIgnoreCase))
            path = path.Substring(shell32Path.Length).Trim(QuoteAndSpace);

        int invalidChar = path.IndexOfAny(Path.GetInvalidPathChars());
        if (invalidChar > -1)
            path = path.Remove(invalidChar);

        int switchIndex = path.IndexOf(" /", StringComparison.Ordinal);
        if (switchIndex > -1)
            path = path.Remove(switchIndex);

        // cut everything after the file extension (arguments that were not separated by " /")
        string extension = Regex.Replace(Path.GetExtension(path), "[^A-Z0-9.]", "-", RegexOptions.IgnoreCase);
        int dash = extension.IndexOf('-');
        if (dash > 0)
            extension = extension.Remove(dash);
        int extensionIndex = path.IndexOf(extension, 0, StringComparison.OrdinalIgnoreCase);
        if (extensionIndex >= 0 && extensionIndex + extension.Length < path.Length)
            path = path.Remove(extensionIndex + extension.Length);

        return path.Contains('\\') ? path : SearchInPath(path);
    }

    /// <summary>
    /// Like <see cref="CleanExePath(string?)"/>, but with <paramref name="preserveResourceInfo"/>
    /// keeps what follows a .dll (the icon index of "shell32.dll,-5" style references).
    /// </summary>
    public static string? CleanExePath(string? command, bool preserveResourceInfo) {
        if (!preserveResourceInfo)
            return CleanExePath(command);

        if (command == null || command.StartsWith("\"%1\"", StringComparison.Ordinal))
            return null;

        string name = command.Trim(QuoteAndSpace);
        string rundll32Path = Environment.SystemDirectory + @"\rundll32.exe";
        string expanded = Environment.ExpandEnvironmentVariables(name);
        string path = expanded.StartsWith(rundll32Path, StringComparison.OrdinalIgnoreCase)
            ? expanded.Substring(rundll32Path.Length).Trim(QuoteAndSpace)
            : name;

        string? resourceSuffix = null;
        int exeIndex = path.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
        int dllIndex = path.IndexOf(".dll", StringComparison.OrdinalIgnoreCase);
        if (exeIndex > -1 && !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) {
            int end = exeIndex + 4;
            if (end < path.Length)
                path = path.Remove(end);
        } else if (dllIndex > -1 && !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) {
            int end = dllIndex + 4;
            if (end < path.Length) {
                resourceSuffix = path.Substring(end);
                path = path.Remove(end);
            }
        }

        return path.Contains('\\') ? path + resourceSuffix : SearchInPath(path);
    }

    private static string RemoveLeadingPrefix(string path, params string[] prefixes) {
        foreach (string prefix in prefixes) {
            if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return path.Substring(prefix.Length);
        }
        return path;
    }

    private static string SearchInPath(string fileName) {
        var buffer = new StringBuilder(SearchPathBufferSize);
        SearchPath(null, fileName, null, buffer.Capacity, buffer, out _);
        string found = buffer.ToString();
        return found.Length > 0 ? found : FindInAppPaths(fileName) ?? found;
    }

    /// <summary>Programs such as chrome.exe are not on the PATH; they register their location under "App Paths".</summary>
    private static string? FindInAppPaths(string fileName) {
        if (fileName.Length == 0)
            return null;

        string key = Path.HasExtension(fileName) ? fileName : fileName + ".exe";
        foreach (RegistryKey hive in new[] { Registry.CurrentUser, Registry.LocalMachine }) {
            using RegistryKey? appPath = hive.TryOpenSubKey(AppPathsPath + key);
            string? location = appPath.TryGetValue(string.Empty);
            if (!string.IsNullOrEmpty(location))
                return Environment.ExpandEnvironmentVariables(location.Trim('"'));
        }
        return null;
    }
}
