using System.Collections;

namespace FileAssociationLibrary;

/// <summary>An application listed under HKLM\Software\RegisteredApplications.</summary>
public class RegisteredApplication {
    private string? resolvedName;
    private string? resolvedDescription;

    public RegisteredApplication(string name, string regPath) {
        Name = name;
        RegistryName = name;
        RegPath = regPath;
    }

    /// <summary>Value name under RegisteredApplications, or the ApplicationName of its capabilities.</summary>
    public string Name { get; set; }

    /// <summary>The value name under RegisteredApplications; language neutral, unlike <see cref="DisplayName"/>.</summary>
    public string RegistryName { get; }

    public string RegPath { get; }
    public string? Description { get; set; }
    public string? DefaultIconPath { get; set; }

    /// <summary>All protocols and extensions the application declares it can open.</summary>
    public List<string> Capabilities { get; } = new();

    /// <summary>Capabilities for which this application is currently the user's choice.</summary>
    public List<string> Controlled { get; } = new();

    /// <summary>Capability (protocol or extension) to ProgID.</summary>
    public Hashtable ProgIDs { get; } = new();

    public string DisplayName => resolvedName ??= Resolve(Name);

    public string DisplayDescription => resolvedDescription ??= Resolve(Description);

    public override string ToString() => DisplayName;

    private static string Resolve(string? text) {
        if (text == null)
            return string.Empty;
        if (!text.StartsWith('@'))
            return text;

        // UWP apps register "@{PackageFullName?ms-resource://...}", which only the shell can resolve
        if (text.StartsWith("@{")) {
            string? resolved = FileAssociationManager.GetPackageResourceString(text);
            if (!string.IsNullOrWhiteSpace(resolved))
                return resolved;

            // unresolvable: at least show the package name instead of the raw string
            string package = text.Substring(2).Split('?')[0].Split('_')[0];
            return package.Length > 0 ? package : text;
        }

        return FileAssociationManager.GetResourceString(text) ?? text;
    }
}
