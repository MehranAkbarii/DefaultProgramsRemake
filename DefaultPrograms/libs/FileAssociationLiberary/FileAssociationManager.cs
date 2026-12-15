using System.Security;
using Microsoft.Win32;

namespace FileAssociationLibrary;

/// <summary>
/// Reads file association information from the registry.
/// Split over several files: this one (extension / ProgID / description), .Verbs, .Resources, .Paths and .Applications.
/// </summary>
public partial class FileAssociationManager {
    private const string ClassesPath = @"Software\Classes\";
    private const string FileExtsPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\";

    public ExtensionInfo GetExtensionInfo(string extension) =>
        new(extension, GetProgID(extension));

    public static string? GetPerceivedType(string? extension) {
        if (string.IsNullOrEmpty(extension))
            return null;
        try {
            return Registry.GetValue(@"HKEY_CLASSES_ROOT\" + extension, "PerceivedType", null) as string;
        } catch (SecurityException) {
            System.Diagnostics.Trace.WriteLine("GetPerceivedType: SecurityException for " + extension);
            return null;
        }
    }

    // ------------------------------------------------------------------ ProgID

    /// <summary>
    /// Finds the ProgID of an extension. Sources in order of precedence:
    /// the user's explicit choice, the user's class registration, the machine class registration.
    /// </summary>
    private static ProgID? GetProgID(string extension) =>
        CreateProgID(ReadString(Registry.CurrentUser, FileExtsPath + extension + @"\UserChoice", "Progid"), isSpad: true, userFirst: true)
        ?? CreateProgID(ReadString(Registry.CurrentUser, ClassesPath + extension, string.Empty), isSpad: false, userFirst: true)
        ?? CreateProgID(ReadString(Registry.LocalMachine, ClassesPath + extension, string.Empty), isSpad: false, userFirst: false);

    private static ProgID? CreateProgID(string? progIdName, bool isSpad, bool userFirst) {
        if (string.IsNullOrEmpty(progIdName))
            return null;

        RegistryKey? key = userFirst
            ? OpenClass(Registry.CurrentUser, progIdName) ?? OpenClass(Registry.LocalMachine, progIdName)
            : OpenClass(Registry.LocalMachine, progIdName) ?? OpenClass(Registry.CurrentUser, progIdName);
        if (key == null)
            return null;

        // "CLSID\{...}" ProgIDs are only usable when the class has a name.
        if (progIdName.StartsWith(@"CLSID\", StringComparison.Ordinal) && key.TryGetValue(string.Empty) == null)
            return null;

        return new ProgID {
            KeyName = progIdName,
            LocationKey = key,
            IsSpad = isSpad,
            NeverShowExt = key.GetValueNames().Contains("NeverShowExt", StringComparer.OrdinalIgnoreCase),
        };
    }

    private static RegistryKey? OpenClass(RegistryKey hive, string classPath) =>
        hive.TryOpenSubKey(ClassesPath + classPath);

    private static string? ReadString(RegistryKey hive, string path, string valueName) {
        using RegistryKey? key = hive.TryOpenSubKey(path);
        return key.TryGetValue(valueName);
    }

    // ------------------------------------------------------------------ description

    /// <summary>
    /// Description of the file type: FriendlyTypeName before the class default value, the user's
    /// registration before the machine's. The first candidate wins; when there is none, "EXT File".
    /// </summary>
    public static FileTypeDescription GetTypeDescriptionView(ExtensionInfo extension) {
        string fallback = DefaultTypeName(extension.Extension);
        ProgID? progId = extension.ProgID;
        if (progId?.LocationKey == null)
            return new FileTypeDescription(fallback);

        using RegistryKey? userKey = OpenClass(Registry.CurrentUser, progId.KeyName);
        using RegistryKey? systemKey = OpenClass(Registry.LocalMachine, progId.KeyName);
        RegistryKey?[] keys = { userKey, systemKey };

        var candidates = new List<string?>();
        foreach (RegistryKey? key in keys) {
            if (key?.GetValue("FriendlyTypeName") is string friendlyName)
                candidates.Add(friendlyName);
        }
        foreach (RegistryKey? key in keys) {
            if (key == null)
                continue;
            string? classDescription = key.GetValue(string.Empty) as string;
            candidates.Add(classDescription == string.Empty ? fallback : classDescription);
        }

        return new FileTypeDescription(candidates.Count > 0 ? candidates[0] : fallback);
    }

    private static string DefaultTypeName(string extension) =>
        extension.Trim('.').ToUpperInvariant() + " File";
}
