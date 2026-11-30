using Microsoft.Win32;

namespace FileAssociationLibrary;

public partial class FileAssociationManager {
    private const string SystemFileAssociations = @"SystemFileAssociations\";
    private const string UserClassesPrefix = @"HKEY_CURRENT_USER\Software\Classes\";
    private const string SystemClassesPrefix = @"HKEY_LOCAL_MACHINE\Software\Classes\";

    // Indexes into the levels array of GetContextMenu: 0 ProgID, 1 extension, 2 perceived type, 3 "*", 4 AllFilesystemObjects.
    // The level that supplies the default verb comes first; the remaining levels follow in their usual order.
    private static readonly int[][] MergeOrders = {
        new[] { 0, 1, 2, 3, 4 },
        new[] { 1, 2, 3, 4, 0 },
        new[] { 2, 3, 4, 1, 0 },
        new[] { 3, 4, 2, 1, 0 },
        new[] { 4, 3, 2, 1, 0 },
    };

    /// <summary>
    /// Builds the effective verb list of an extension from the ProgID, the extension, its perceived
    /// type, "*" and AllFilesystemObjects. Each level merges machine and user registrations (user wins);
    /// when a verb exists on several levels the one from the highest-priority level is kept.
    /// </summary>
    internal static VerbList GetContextMenu(ExtensionInfo info) {
        if (info.ProgID == null)
            System.Diagnostics.Trace.WriteLine("GetContextMenu: no ProgID for " + info.Extension);

        VerbList[] levels = {
            info.ProgID == null ? new VerbList() : MergeVerbs(info.ProgID.KeyName),
            MergeVerbs(SystemFileAssociations + info.Extension),
            info.PerceivedType.Length == 0 ? new VerbList() : MergeVerbs(SystemFileAssociations + info.PerceivedType),
            MergeVerbs("*"),
            MergeVerbs("AllFilesystemObjects"),
        };

        int defaultLevel = Array.FindIndex(levels, level => level.DefaultVerb != null);
        var result = new VerbList {
            DefaultVerbKeyName = defaultLevel >= 0 ? levels[defaultLevel].DefaultVerbKeyName : null,
        };

        foreach (int level in MergeOrders[defaultLevel >= 0 ? defaultLevel : levels.Length - 1])
            result.Verbs.AddRange(levels[level].Verbs);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        result.Verbs = result.Verbs.Where(verb => seen.Add(verb.KeyName)).ToList();
        return result;
    }

    private static VerbList MergeVerbs(string classPath) {
        using RegistryKey? system = Registry.LocalMachine.TryOpenSubKey(ClassesPath + classPath);
        using RegistryKey? user = Registry.CurrentUser.TryOpenSubKey(ClassesPath + classPath);
        return HorizontalMerge(GetVerbs(system), GetVerbs(user));
    }

    /// <summary>Reads the verbs under the "shell" subkey of a class key.</summary>
    public static VerbList GetVerbs(RegistryKey? location) {
        var list = new VerbList();
        using RegistryKey? shell = location.TryOpenSubKey("shell");
        if (shell == null)
            return list;

        // The default value of "shell" names the default verb (it may hold a space separated list).
        string? defaultVerbs = shell.GetValue(string.Empty) as string;
        int space = defaultVerbs?.IndexOf(' ') ?? -1;
        list.DefaultVerbKeyName = space == -1 ? defaultVerbs : defaultVerbs!.Substring(0, space);
        list.HomogenousVerbsLocation = KeyToLocation(location);

        foreach (string verbName in shell.GetSubKeyNames()) {
            using RegistryKey? verbKey = shell.TryOpenSubKey(verbName);
            if (verbKey == null || verbKey.GetValueNames().Contains("ProgrammaticAccessOnly", StringComparer.OrdinalIgnoreCase))
                continue;

            using RegistryKey? commandKey = verbKey.TryOpenSubKey("command");
            list.Verbs.Add(new Verb(verbName, commandKey.TryGetValue(string.Empty)));
        }
        return list;
    }

    /// <summary>Merges two registrations of the same class; verbs of the more important one replace equally named ones.</summary>
    public static VerbList HorizontalMerge(VerbList lessImportant, VerbList moreImportant) {
        var merged = new VerbList();
        merged.Verbs.AddRange(moreImportant.Verbs);
        merged.Verbs.AddRange(lessImportant.Verbs.Where(verb => !moreImportant.VerbExists(verb.KeyName)));

        if (!string.IsNullOrEmpty(moreImportant.DefaultVerbKeyName) || !string.IsNullOrEmpty(lessImportant.DefaultVerbKeyName)) {
            merged.DefaultVerbKeyName = moreImportant.DefaultVerbKeyName ?? lessImportant.DefaultVerbKeyName;

            if (merged.DefaultVerbKeyName == "printto"
                && moreImportant.HomogenousVerbsLocation == RegistryLocation.UserProgID
                && merged.VerbExists("open")) {
                merged.DefaultVerbKeyName = "open";
            } else if (!merged.VerbExists(merged.DefaultVerbKeyName)) {
                merged.DefaultVerbKeyName = null;
            }
        } else if (moreImportant.HomogenousVerbsLocation == RegistryLocation.UserProgID && merged.VerbExists("open")) {
            merged.DefaultVerbKeyName = "open";
        } else if (lessImportant.HomogenousVerbsLocation == RegistryLocation.SystemProgID && merged.VerbExists("open")) {
            merged.DefaultVerbKeyName = "open";
        }

        // keep the default verb first
        Verb? defaultVerb = merged.DefaultVerb;
        if (defaultVerb != null && merged.Verbs.IndexOf(defaultVerb) > 0) {
            merged.Verbs.Remove(defaultVerb);
            merged.Verbs.Insert(0, defaultVerb);
        }
        return merged;
    }

    /// <summary>Tells which kind of class registration a key is (ProgID, extension, perceived type, ...).</summary>
    public static RegistryLocation KeyToLocation(RegistryKey? key) {
        if (key == null)
            return RegistryLocation.None;

        string name = key.Name;
        bool isUser;
        string relativePath;
        if (name.StartsWith(SystemClassesPrefix, StringComparison.OrdinalIgnoreCase)) {
            isUser = false;
            relativePath = name.Substring(SystemClassesPrefix.Length);
        } else if (name.StartsWith(UserClassesPrefix, StringComparison.OrdinalIgnoreCase)) {
            isUser = true;
            relativePath = name.Substring(UserClassesPrefix.Length);
        } else {
            return RegistryLocation.None;
        }

        if (relativePath.StartsWith("SystemFileAssociations", StringComparison.OrdinalIgnoreCase)) {
            bool isExtension = relativePath.StartsWith(@"SystemFileAssociations\.", StringComparison.OrdinalIgnoreCase);
            if (isExtension)
                return isUser ? RegistryLocation.UserExtension : RegistryLocation.SystemExtension;
            return isUser ? RegistryLocation.UserPerceivedType : RegistryLocation.SystemPerceivedType;
        }
        if (relativePath.StartsWith('*'))
            return isUser ? RegistryLocation.UserBaseClass : RegistryLocation.SystemBaseClass;
        if (relativePath.StartsWith("AllFileSystemObjects", StringComparison.OrdinalIgnoreCase))
            return isUser ? RegistryLocation.UserAllFSObjects : RegistryLocation.SystemAllFSObjects;

        return isUser ? RegistryLocation.UserProgID : RegistryLocation.SystemProgID;
    }
}
