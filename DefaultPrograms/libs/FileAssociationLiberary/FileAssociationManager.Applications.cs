using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace FileAssociationLibrary;

// Applications registered under Software\RegisteredApplications (machine 64-bit, machine 32-bit and current user).
public partial class FileAssociationManager {
    public static List<RegisteredApplication> GetRegisteredApplications() {
        Trace.WriteLine("GetRegisteredApplications...");
        var applications = new List<RegisteredApplication>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using RegistryKey? fileExts = Registry.CurrentUser.TryOpenSubKey(FileExtsPath);

        foreach (RegistryKey root in OpenRegistrationRoots()) {
            using (root)
                ReadRegisteredApplications(root, fileExts, applications, seen);
        }
        return applications;
    }

    /// <summary>
    /// Where programs register: HKLM (64-bit view), HKLM 32-bit view (32-bit installers) and HKCU (per-user installs).
    /// Programs installed for one user only, or by a 32-bit installer, are not found in the 64-bit machine view alone.
    /// </summary>
    private static IEnumerable<RegistryKey> OpenRegistrationRoots() {
        yield return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default);
        if (Environment.Is64BitOperatingSystem)
            yield return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry32);
        yield return RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default);
    }

    private static void ReadRegisteredApplications(RegistryKey root, RegistryKey? fileExts, List<RegisteredApplication> applications, HashSet<string> seen) {
        using RegistryKey? registered = root.TryOpenSubKey(@"Software\RegisteredApplications");
        if (registered == null)
            return;

        foreach (string name in registered.GetValueNames()) {
            string? capabilitiesPath = registered.GetValue(name, string.Empty) as string;
            if (string.IsNullOrEmpty(capabilitiesPath) || seen.Contains(name))
                continue;

            Trace.WriteLine(name + " @ " + capabilitiesPath);
            using RegistryKey? capabilities = OpenCapabilitiesKey(root, capabilitiesPath, out string usedPath);
            if (capabilities == null) {
                Trace.WriteLine("Unknown Capabilites Key for this Application...");
                continue;
            }
            seen.Add(name);

            var application = new RegisteredApplication(name, capabilitiesPath) {
                Description = capabilities.TryGetValue("ApplicationDescription", string.Empty) as string,
                Name = capabilities.TryGetValue("ApplicationName", name) as string ?? name,
                DefaultIconPath = GetDefaultIconPath(root, usedPath),
            };
            applications.Add(application);

            ReadUrlAssociations(capabilities, application);
            ReadFileAssociations(capabilities, application, fileExts);
        }
    }

    /// <summary>The capabilities path is normally under the root's Software key; 32-bit applications may sit under Wow6432Node.</summary>
    private static RegistryKey? OpenCapabilitiesKey(RegistryKey root, string capabilitiesPath, out string usedPath) {
        usedPath = capabilitiesPath;
        RegistryKey? key = root.TryOpenSubKey(capabilitiesPath);
        if (key != null)
            return key;

        usedPath = Regex.Replace(capabilitiesPath, @"^\\?Software\\", @"Software\WOW6432Node\", RegexOptions.IgnoreCase);
        return root.TryOpenSubKey(usedPath);
    }

    private static void ReadUrlAssociations(RegistryKey capabilities, RegisteredApplication application) {
        using RegistryKey? urlAssociations = capabilities.TryOpenSubKey("URLAssociations");
        if (urlAssociations == null)
            return;

        foreach (string protocol in urlAssociations.GetValueNames()) {
            application.Capabilities.Add(protocol);
            application.ProgIDs[protocol] = urlAssociations.GetValue(protocol);
        }
    }

    private static void ReadFileAssociations(RegistryKey capabilities, RegisteredApplication application, RegistryKey? fileExts) {
        using RegistryKey? fileAssociations = capabilities.TryOpenSubKey("FileAssociations");
        if (fileAssociations == null)
            return;

        foreach (string extension in fileAssociations.GetValueNames()) {
            application.Capabilities.Add(extension);
            if (application.ProgIDs.ContainsKey(extension))
                continue;

            object? progId = fileAssociations.GetValue(extension);
            application.ProgIDs.Add(extension, progId);

            // is this application the one the user picked for the extension?
            using RegistryKey? extensionKey = fileExts.TryOpenSubKey(extension);
            using RegistryKey? userChoice = extensionKey.TryOpenSubKey("UserChoice");
            if (userChoice != null && (progId as string) == (userChoice.GetValue("ProgID") as string))
                application.Controlled.Add(extension);
        }
    }

    private static string? GetDefaultIconPath(RegistryKey root, string capabilitiesPath) {
        try {
            int lastSeparator = capabilitiesPath.LastIndexOf('\\');
            if (lastSeparator <= 0)
                return null;

            using RegistryKey? applicationKey = root.TryOpenSubKey(capabilitiesPath.Substring(0, lastSeparator));
            if (applicationKey == null)
                return null;

            using RegistryKey? iconKey = applicationKey.TryOpenSubKey("DefaultIcon");
            if (iconKey != null)
                return iconKey.TryGetValue(string.Empty);

            using RegistryKey? commandKey = applicationKey.TryOpenSubKey(@"shell\open\command");
            return CleanExePath(commandKey.TryGetValue(string.Empty), true);
        } catch (Exception ex) {
            Trace.WriteLine("GetDefaultIconPath failed: " + ex.Message);
            return null;
        }
    }
}
