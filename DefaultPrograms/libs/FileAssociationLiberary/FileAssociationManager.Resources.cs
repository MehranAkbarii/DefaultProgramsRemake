using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace FileAssociationLibrary;

// Resolution of indirect resource strings ("@%SystemRoot%\system32\shell32.dll,-1234") to text.
public partial class FileAssociationManager {
    private const uint LOAD_LIBRARY_AS_DATAFILE = 2;
    private const int ResourceBufferSize = 1024;
    private static readonly char[] ResourceTrimChars = { '@', ' ', '\'', '"' };

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryEx(string lpFileName, IntPtr hFile, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int LoadString(IntPtr hInstance, int uID, StringBuilder lpBuffer, int nBufferMax);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FreeLibrary(IntPtr hModule);

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHLoadIndirectString(string source, StringBuilder output, int outputLength, IntPtr reserved);

    /// <summary>
    /// Resolves a package resource string, "@{Package_1.0_x64__id?ms-resource://Package/Resources/Name}", with the shell.
    /// Returns null when Windows cannot resolve it.
    /// </summary>
    public static string? GetPackageResourceString(string? source) {
        if (string.IsNullOrEmpty(source))
            return null;

        try {
            var buffer = new StringBuilder(ResourceBufferSize);
            return SHLoadIndirectString(source, buffer, buffer.Capacity, IntPtr.Zero) == 0 && buffer.Length > 0 ? buffer.ToString() : null;
        } catch (Exception ex) {
            Trace.WriteLine("Could not resolve package resource " + source + ": " + ex.Message);
            return null;
        }
    }

    /// <summary>
    /// Resolves "@file,-id" to the text. Tries the module itself, its en-US .mui, then the MUI caches.
    /// Returns the input unchanged when nothing works, and null for null.
    /// </summary>
    public static string? GetResourceString(string? resourcePath) {
        if (resourcePath == null)
            return null;

        (string path, int resourceId) = ParseResourcePath(resourcePath);

        if (!File.Exists(path))
            path = Regex.Replace(path, @"^([a-z]):\\Program Files\\", @"$1:\Program Files (x86)\", RegexOptions.IgnoreCase);

        int id = Math.Abs(resourceId);
        string? text = LoadStringFromModule(path, id);
        if (text != null)
            return text;

        int lastSeparator = path.LastIndexOf('\\');
        if (lastSeparator >= 0) {
            string muiPath = path.Remove(lastSeparator) + @"\en-US" + path.Remove(0, lastSeparator) + ".mui";
            if (File.Exists(muiPath)) {
                text = LoadStringFromModule(muiPath, id);
                if (text != null)
                    return text;
            }
        }

        text = FindInMuiCache(resourcePath) ?? FindInShellMuiCache(path);
        if (text != null)
            return text;

        if (resourcePath.Contains("Program Files (x86)") || resourcePath.Contains("%ProgramFiles(x86)%")) {
            string retry = resourcePath.Replace("Program Files (x86)", "Program Files").Replace("%ProgramFiles(x86)%", "%ProgramFiles%");
            string? resolved = GetResourceString(retry);
            if (!string.IsNullOrEmpty(resolved) && resolved != retry)
                return resolved;
        }

        Trace.WriteLine("Could not resolve resource string: " + resourcePath);
        return resourcePath;
    }

    /// <summary>Splits "@path,-id" into the expanded file path and the (negative) resource id.</summary>
    private static (string Path, int ResourceId) ParseResourcePath(string resourcePath) {
        string[] parts = resourcePath.Split(',');
        if (parts.Length != 2)
            return (Environment.ExpandEnvironmentVariables(resourcePath.Trim(ResourceTrimChars)), 0);

        string path = Environment.ExpandEnvironmentVariables(parts[0].Trim(ResourceTrimChars));

        // keep the optional sign and the digits, drop anything after them
        string idText = parts[1].Trim();
        int length = 1;
        while (length < idText.Length && idText[length] >= '0' && idText[length] <= '9')
            length++;
        if (length < idText.Length)
            idText = idText.Substring(0, length);

        // invariant culture: the id text is machine written, whatever the user's number format is
        if (!int.TryParse(idText.Trim(ResourceTrimChars), NumberStyles.Integer, CultureInfo.InvariantCulture, out int resourceId))
            Trace.WriteLine("GetResourceString: TryParse failed on " + resourcePath);

        return (path, resourceId);
    }

    private static string? LoadStringFromModule(string modulePath, int id) {
        IntPtr module = LoadLibraryEx(modulePath, IntPtr.Zero, LOAD_LIBRARY_AS_DATAFILE);
        if (module == IntPtr.Zero)
            return null;

        try {
            var buffer = new StringBuilder(ResourceBufferSize);
            return LoadString(module, id, buffer, buffer.Capacity) > 0 ? buffer.ToString() : null;
        } finally {
            FreeLibrary(module);
        }
    }

    private static string? FindInMuiCache(string resourcePath) {
        object? generation = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\MUI\StringCacheSettings", "StringCacheGeneration", null);
        if (generation is not int generationNumber)
            return null;

        using RegistryKey? cache = Registry.CurrentUser.TryOpenSubKey(@"Software\Classes\Local Settings\MuiCache\" + generationNumber.ToString("X"));
        if (cache == null)
            return null;

        foreach (string subKeyName in cache.GetSubKeyNames()) {
            using RegistryKey? subKey = cache.TryOpenSubKey(subKeyName);
            if (subKey == null)
                continue;

            foreach (string valueName in subKey.GetValueNames()) {
                if (!string.Equals(Environment.ExpandEnvironmentVariables(valueName), resourcePath, StringComparison.OrdinalIgnoreCase))
                    continue;

                string? text = subKey.GetValue(valueName) as string;
                if (!string.IsNullOrEmpty(text))
                    return text;
            }
        }
        return null;
    }

    private static string? FindInShellMuiCache(string path) {
        if (path.Length == 0)
            return null; // would match every cache entry

        using RegistryKey? cache = Registry.CurrentUser.TryOpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\MuiCache");
        if (cache == null)
            return null;

        foreach (string valueName in cache.GetValueNames()) {
            if (!valueName.StartsWith(path, StringComparison.OrdinalIgnoreCase))
                continue;

            string? text = cache.GetValue(valueName) as string;
            if (!string.IsNullOrEmpty(text))
                return text;
        }
        return null;
    }
}
