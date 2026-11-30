using Microsoft.Win32;

namespace FileAssociationLibrary;

/// <summary>
/// Finds the program that opens an extension by looking at the ProgIDs registered for it.
/// Used when the verb based lookup of <see cref="AppAssociation.GetDefaultHandler"/> finds nothing.
/// </summary>
internal static class DefaultHandlerResolver {
    private const string ExplorerFileExts = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FileExts\";

    /// <summary>The first ProgID that resolves to a program name wins; otherwise "Unknown application".</summary>
    public static string FromOpenWithProgIds(string extension) {
        foreach (string progId in EnumerateCandidateProgIds(extension)) {
            string? name = FromProgId(progId);
            if (!string.IsNullOrEmpty(name))
                return name;
        }
        return AppAssociation.UnknownApplication;
    }

    /// <summary>Program name of a ProgID: the package name for UWP apps, otherwise the program in its open command.</summary>
    public static string? FromProgId(string progId) => ProgIdNames.Resolve(progId);

    /// <summary>
    /// ProgIDs registered for an extension, most specific first: the user's class key, the Explorer
    /// "open with" list, then the merged classes root (second entry as well, the first is often a placeholder).
    /// </summary>
    private static IEnumerable<string> EnumerateCandidateProgIds(string extension) {
        (RegistryKey Hive, string Path, int Index)[] sources = {
            (Registry.CurrentUser, $@"SOFTWARE\Classes\{extension}\OpenWithProgids", 0),
            (Registry.CurrentUser, $@"{ExplorerFileExts}{extension}\OpenWithProgids", 1),
            (Registry.ClassesRoot, $@"{extension}\OpenWithProgids", 0),
            (Registry.ClassesRoot, $@"{extension}\OpenWithProgids", 1),
        };

        foreach (var (hive, path, index) in sources) {
            string? progId = ValueNameAt(hive, path, index);
            if (!string.IsNullOrEmpty(progId))
                yield return progId;
        }
    }

    private static string? ValueNameAt(RegistryKey hive, string path, int index) {
        using RegistryKey? key = hive.TryOpenSubKey(path);
        string[]? names = key?.GetValueNames();
        return names != null && index < names.Length ? names[index] : null;
    }
}
