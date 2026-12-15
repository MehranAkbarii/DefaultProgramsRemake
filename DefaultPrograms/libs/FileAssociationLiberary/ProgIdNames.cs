using Microsoft.Win32;

namespace FileAssociationLibrary;

/// <summary>Finds a readable application name for a ProgID.</summary>
internal static class ProgIdNames {
    /// <summary>
    /// Tries, in order: the package name (UWP "AppX..." ProgIDs), the program in the open command,
    /// the package of an AppUserModelID, the class' ApplicationName and the COM class of a DelegateExecute verb.
    /// Returns null when none of them yields a name.
    /// </summary>
    public static string? Resolve(string progId) {
        if (string.IsNullOrEmpty(progId))
            return null;

        if (progId.StartsWith("AppX", StringComparison.Ordinal))
            return NullIfEmpty(AppAssociation.getUWPappNameFromProgID(progId));

        return FromCommand(progId)
            ?? NullIfEmpty(AppAssociation.getUWPappNameFromProgID(progId))
            ?? FromApplicationName(progId)
            ?? FromDelegateExecuteClass(progId);
    }

    private static string? FromCommand(string progId) {
        string commandPath = progId + @"\shell\Open\command";
        return FromCommandKey(Registry.LocalMachine, @"SOFTWARE\Classes\" + commandPath)
            ?? FromCommandKey(Registry.ClassesRoot, commandPath);
    }

    private static string? FromCommandKey(RegistryKey hive, string path) {
        using RegistryKey? key = hive.TryOpenSubKey(path);
        if (key == null)
            return null;

        string? program = FileAssociationManager.CleanExePath(key.TryGetValue(string.Empty), false);
        return NullIfEmpty(ProgramNames.GetFriendlyName(program ?? string.Empty));
    }

    private static string? FromApplicationName(string progId) {
        using RegistryKey? key = Registry.ClassesRoot.TryOpenSubKey(progId + @"\Application");
        return Localize(key.TryGetValue("ApplicationName"));
    }

    /// <summary>Verbs without a command run a COM class (DelegateExecute); the class' own name is the best we have.</summary>
    private static string? FromDelegateExecuteClass(string progId) {
        using RegistryKey? command = Registry.ClassesRoot.TryOpenSubKey(progId + @"\shell\open\command");
        string? clsid = command.TryGetValue("DelegateExecute");
        if (string.IsNullOrEmpty(clsid))
            return null;

        using RegistryKey? classKey = Registry.ClassesRoot.TryOpenSubKey(@"CLSID\" + clsid);
        return Localize(classKey.TryGetValue(string.Empty));
    }

    private static string? Localize(string? text) {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        return NullIfEmpty(text.StartsWith('@') ? FileAssociationManager.GetResourceString(text) : text);
    }

    private static string? NullIfEmpty(string? text) =>
        string.IsNullOrWhiteSpace(text) || text.StartsWith('@') ? null : text;
}
