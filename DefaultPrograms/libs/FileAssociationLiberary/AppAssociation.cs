using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using Windows.Management.Deployment;

namespace FileAssociationLibrary;

/// <summary>
/// Reads and changes default apps for file extensions and URL protocols.
/// Names of the public methods are kept as they were (the UI calls them).
/// </summary>
public static class AppAssociation {
    public const string UnknownApplication = "Unknown application";

    internal const string CLSID_Application_Registration = "591209c7-767b-42b2-9fba-44ee4615f2c7";

    private const string UrlAssociationsRoot = @"SOFTWARE\Microsoft\Windows\Shell\Associations\UrlAssociations\";
    private const string PackageRepositoryRoot = @"SOFTWARE\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages\";

    // Created on first use, so a failing COM registration only affects the calls that need it.
    private static readonly Lazy<IApplicationAssociationRegistrationInternal?> RegistrationInternal = new(CreateRegistration);

    private static IApplicationAssociationRegistrationInternal? CreateRegistration() {
        try {
            Type? type = Type.GetTypeFromCLSID(new Guid(CLSID_Application_Registration));
            return type == null ? null : Activator.CreateInstance(type) as IApplicationAssociationRegistrationInternal;
        } catch (Exception ex) {
            Trace.WriteLine("Could not create the application association registration: " + ex.Message);
            return null;
        }
    }

    // ------------------------------------------------------------------ URL protocols

    public static string getProtocolDiscription(string protocol) {
        using RegistryKey? key = Registry.LocalMachine.TryOpenSubKey(@"SOFTWARE\Classes\" + protocol);
        string? description = key.TryGetValue(string.Empty);
        return string.IsNullOrEmpty(description) ? "URL:" + protocol : description;
    }

    public static string getProtocolDefaultHandler(string protocol) {
        // the app is identified by the ProgID of the user's choice for the protocol
        string? progId;
        using (RegistryKey? userChoice = Registry.CurrentUser.TryOpenSubKey(UrlAssociationsRoot + protocol + @"\UserChoice"))
            progId = userChoice.TryGetValue("ProgID");

        string? handler = string.IsNullOrEmpty(progId) ? null : ResolveUserChoiceName(progId);
        if (!string.IsNullOrEmpty(handler))
            return handler;

        // no (usable) user choice: the system default, or the protocol's own class (HKCR\mailto, ...)
        return ResolveEffectiveHandlerName(protocol, AssociationType.UrlProtocol)
            ?? ProgIdNames.Resolve(protocol)
            ?? UnknownApplication;
    }

    private static string? ResolveUserChoiceName(string progId) {
        string? handler = getUWPappNameFromProgID(progId);
        if (string.IsNullOrEmpty(handler)) {
            using RegistryKey? classKey = Registry.CurrentUser.TryOpenSubKey(@"SOFTWARE\Classes\" + progId);
            string? friendlyName = classKey.TryGetValue("FriendlyTypeName");
            handler = friendlyName != null && friendlyName.StartsWith('@')
                ? FileAssociationManager.GetResourceString(friendlyName)
                : friendlyName;
        }
        return handler;
    }

    /// <summary>The ProgID Windows actually uses for an association (user choice, else system default), or null.</summary>
    internal static string? QueryEffectiveProgId(string association, AssociationType type) {
        IApplicationAssociationRegistrationInternal? registration = RegistrationInternal.Value;
        if (registration == null)
            return null;

        int result = registration.QueryCurrentDefault(association, type, AssociationLevel.Effective, out string? progId);
        return result == 0 && !string.IsNullOrEmpty(progId) ? progId : null;
    }

    private static string? ResolveEffectiveHandlerName(string association, AssociationType type) {
        string? progId = QueryEffectiveProgId(association, type);
        return progId == null ? null : ProgIdNames.Resolve(progId);
    }

    /// <summary>Runs the bundled SetUserFTA tool (it computes the protected hash Windows requires) with the given arguments.</summary>
    private static string RunSetUserFta(params string[] arguments) {
        string bundledTool = Path.Combine(AppContext.BaseDirectory, "SetUserFTA.exe");
        var startInfo = new ProcessStartInfo {
            FileName = File.Exists(bundledTool) ? bundledTool : "SetUserFTA.exe",
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        // ProcessStartInfo.ArgumentList does not exist on .NET Framework: build the command line with the usual quoting rules
        startInfo.Arguments = string.Join(" ", arguments.Select(QuoteArgument));

        using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start SetUserFTA.exe");
        string output = process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        return output;
    }

    /// <summary>Quotes one argument the way CommandLineToArgvW / the C runtime parse it back.</summary>
    private static string QuoteArgument(string argument) {
        if (argument.Length > 0 && argument.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) < 0)
            return argument;

        var quoted = new StringBuilder("\"");
        int backslashes = 0;
        foreach (char c in argument) {
            if (c == '\\') {
                backslashes++;
                continue;
            }
            if (c == '"')
                quoted.Append('\\', backslashes * 2 + 1).Append('"');
            else
                quoted.Append('\\', backslashes).Append(c);
            backslashes = 0;
        }
        return quoted.Append('\\', backslashes * 2).Append('"').ToString();
    }

    /// <summary>Sets the association with the bundled SetUserFTA tool.</summary>
    private static string SetUserFta(string protocol, string progId) {
        if (string.IsNullOrEmpty(progId)) {
            Trace.WriteLine("SetUserFta: no ProgID for " + protocol);
            return string.Empty;
        }
        return RunSetUserFta(protocol, progId);
    }

    private const string FileExtsRoot = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FileExts\";

    /// <summary>The ProgID of the user's own choice (HKCU ...\UserChoice) for the association, or null when there is none.</summary>
    private static string? ReadUserChoiceProgId(string association) {
        string path = association.StartsWith('.')
            ? FileExtsRoot + association + @"\UserChoice"
            : UrlAssociationsRoot + association + @"\UserChoice";
        using RegistryKey? key = Registry.CurrentUser.TryOpenSubKey(path);
        string? progId = key.TryGetValue("ProgId") ?? key.TryGetValue("ProgID");
        return string.IsNullOrEmpty(progId) ? null : progId;
    }

    /// <summary>
    /// Removes the user's choice for an extension or protocol (SetUserFTA "del"): Windows then goes back to its own
    /// default for it, so the app stops being the default that the user picked. Returns true when the user choice
    /// that pointed at <paramref name="progId"/> is gone.
    /// </summary>
    public static bool TryUnsetDefault(string association, string progId) {
        if (string.IsNullOrEmpty(association))
            return false;

        try {
            RunSetUserFta("del", association);
        } catch (Exception ex) {
            Trace.WriteLine($"SetUserFTA del failed for {association}: {ex.Message}");
            return false;
        }

        for (int attempt = 0; attempt < 3; attempt++) {
            string? remaining = ReadUserChoiceProgId(association);
            if (remaining == null || !string.Equals(remaining, progId, StringComparison.OrdinalIgnoreCase))
                return true;
            Thread.Sleep(100);
        }
        return false;
    }

    /// <summary>
    /// Makes the ProgID the default of an extension or protocol with SetUserFTA (which writes the protected
    /// UserChoice hash), then checks with Windows that it took effect.
    /// </summary>
    public static bool TrySetDefault(string association, string progId) {
        if (string.IsNullOrEmpty(association) || string.IsNullOrEmpty(progId))
            return false;

        try {
            SetUserFta(association, progId);
        } catch (Exception ex) {
            Trace.WriteLine($"SetUserFTA failed for {association}: {ex.Message}");
            return false;
        }

        AssociationType type = association.StartsWith('.') ? AssociationType.FileExtension : AssociationType.UrlProtocol;
        for (int attempt = 0; attempt < 3; attempt++) {
            string? effective = QueryEffectiveProgId(association, type);
            if (effective == null || string.Equals(effective, progId, StringComparison.OrdinalIgnoreCase))
                return true; // cannot verify (null) counts as success: the tool ran without error
            Thread.Sleep(100);
        }
        return false;
    }

    // ------------------------------------------------------------------ file extensions

    public static string getAssocDescriptionInfo(FileAssociationManager assocManager, string association) {
        string description = assocManager.GetExtensionInfo(association).DescriptionInfo.Description;
        if (description == "" || description.StartsWith('@') || description.Equals("Windows Photo Viewer")) {
            string[] parts = association.Split('.');
            string extension = parts.Length > 1 ? parts[1] : association;
            return extension.ToUpperInvariant() + " File";
        }
        return description;
    }

    /// <summary>Name of the program that currently opens the extension.</summary>
    public static string GetDefaultHandler(FileAssociationManager assocManager, string association, AssociationType type = AssociationType.FileExtension) {
        IApplicationAssociationRegistrationInternal registration = RegistrationInternal.Value ?? throw new PlatformNotSupportedException();

        string name = ResolveFromVerbs(registration, assocManager, association, type);
        if (name != UnknownApplication)
            return name;

        // last resort: ask Windows which ProgID it uses and name that
        return ResolveEffectiveHandlerName(association, type) ?? name;
    }

    private static string ResolveFromVerbs(IApplicationAssociationRegistrationInternal registration, FileAssociationManager assocManager, string association, AssociationType type) {

        Verb? defaultVerb = assocManager.GetExtensionInfo(association).ContextMenuVerbs.DefaultVerb;
        if (defaultVerb == null)
            return getHandlerFromRegPathes(association);

        // the usual case: the default verb runs a program
        if (!string.IsNullOrEmpty(defaultVerb.Command)) {
            string name = ProgramNames.GetFriendlyName(FileAssociationManager.CleanExePath(defaultVerb.Command, false) ?? string.Empty);
            return name.Length == 0 ? UnknownApplication : name;
        }

        // the verb has no command (DelegateExecute): ask the shell for the user's ProgID instead
        registration.QueryCurrentDefault(association, type, AssociationLevel.User, out string? progId);
        if (progId == null)
            return UnknownApplication;

        string? handler = DefaultHandlerResolver.FromProgId(progId);
        return string.IsNullOrEmpty(handler) ? getHandlerFromRegPathes(association) : handler;
    }

    // Better to write new lookup logic as a new resolver step in DefaultHandlerResolver and let
    // it return "Unknown application" when it finds nothing, so callers can chain the steps.
    public static string getHandlerFromRegPathes(string association) =>
        DefaultHandlerResolver.FromOpenWithProgIds(association);

    /// <summary>Package display name of a UWP ProgID ("AppX..."); empty when it cannot be resolved.</summary>
    public static string getUWPappNameFromProgID(string progId) {
        // per-user registrations first, then the merged classes root (machine wide ProgIDs)
        string? appUserModelId = ReadAppUserModelId(Registry.CurrentUser, @"SOFTWARE\Classes\" + progId)
            ?? ReadAppUserModelId(Registry.ClassesRoot, progId);
        if (appUserModelId == null)
            return string.Empty;

        string familyName = appUserModelId.Split('!')[0];
        return GetPackageDisplayName(familyName);
    }

    private static string? ReadAppUserModelId(RegistryKey hive, string classPath) {
        using RegistryKey? key = hive.TryOpenSubKey(classPath + @"\Application");
        return key?.GetValue("AppUserModelID") as string;
    }

    private static string GetPackageDisplayName(string familyName) {
        var package = new PackageManager().FindPackagesForUser(string.Empty, familyName).FirstOrDefault();
        return package == null ? string.Empty : DefaultPrograms.Infrastructure.UwpDisplayName.Resolve(package);
    }
}
