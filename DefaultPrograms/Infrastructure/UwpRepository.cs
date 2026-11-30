using Microsoft.Win32;

namespace DefaultPrograms.Infrastructure;

/// <summary>
/// The per-user package repository in the registry also lists what each package handles
/// (HKCU\...\Repository\Packages\&lt;full name&gt;\&lt;app&gt;\Capabilities). It needs no access to the package folder,
/// which is protected for some system packages.
/// </summary>
internal static class UwpRepository {
    private const string PackagesPath = @"SOFTWARE\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages\";

    /// <returns>Protocol and extension names with the ProgID the package registered for each.</returns>
    public static (IReadOnlyDictionary<string, string> Protocols, IReadOnlyDictionary<string, string> FileTypes) Read(string packageFullName) {
        var protocols = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var fileTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        using RegistryKey? package = Registry.CurrentUser.OpenSubKey(PackagesPath + packageFullName);
        if (package != null) {
            foreach (string application in package.GetSubKeyNames()) {
                using RegistryKey? capabilities = package.OpenSubKey(application + @"\Capabilities");
                if (capabilities == null)
                    continue;

                Collect(capabilities, "URLAssociations", protocols);
                Collect(capabilities, "FileAssociations", fileTypes);
            }
        }
        return (protocols, fileTypes);
    }

    private static void Collect(RegistryKey capabilities, string subKeyName, Dictionary<string, string> target) {
        using RegistryKey? key = capabilities.OpenSubKey(subKeyName);
        if (key == null)
            return;

        foreach (string name in key.GetValueNames()) {
            if (!string.IsNullOrEmpty(name))
                target[name] = key.GetValue(name) as string ?? string.Empty;
        }
    }
}
