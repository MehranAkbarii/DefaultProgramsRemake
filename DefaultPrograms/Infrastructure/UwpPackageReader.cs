using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Windows.Management.Deployment;
using Package = Windows.ApplicationModel.Package;

namespace DefaultPrograms.Infrastructure;

/// <summary>What the manifest of an installed UWP package declares.</summary>
internal sealed record UwpPackage(
    string DisplayName,
    string FamilyName,
    IReadOnlyList<string> Protocols,
    IReadOnlyList<string> FileTypes,
    string Description,
    IReadOnlyDictionary<string, string> ProgIds);

internal interface IUwpPackageReader {
    IReadOnlyList<UwpPackage> ReadAll();
}

/// <summary>
/// Reads what every package installed for the current user handles: from its AppxManifest.xml and,
/// as a second source that also works when the package folder is not readable, from the package repository.
/// </summary>
internal sealed class UwpPackageReader : IUwpPackageReader {
    public IReadOnlyList<UwpPackage> ReadAll() {
        var packageManager = new PackageManager();
        var packages = new List<UwpPackage>();
        foreach (Package package in packageManager.FindPackagesForUser(string.Empty)) {
            try {
                if (package.IsFramework || package.IsResourcePackage)
                    continue;

                var protocols = new List<string>();
                var fileTypes = new List<string>();
                XDocument? manifest = ReadManifest(package, protocols, fileTypes);

                string displayName = UwpDisplayName.Resolve(package, manifest);
                if (string.IsNullOrWhiteSpace(displayName))
                    continue;

                var repository = UwpRepository.Read(package.Id.FullName);
                protocols.AddRange(repository.Protocols.Keys);
                fileTypes.AddRange(repository.FileTypes.Keys);

                // what each protocol / extension is registered to: the ProgID that makes the package its handler
                var progIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var pair in repository.Protocols.Concat(repository.FileTypes)) {
                    if (!string.IsNullOrEmpty(pair.Value))
                        progIds[pair.Key] = pair.Value;
                }

                packages.Add(new UwpPackage(
                    displayName,
                    package.Id.FamilyName,
                    protocols.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                    fileTypes.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                    package.Description ?? string.Empty,
                    progIds));
            } catch (Exception ex) {
                Trace.WriteLine($"Skipping package {package.Id.FullName}: {ex.Message}");
            }
        }
        return packages;
    }

    private static XDocument? ReadManifest(Package package, List<string> protocols, List<string> fileTypes) {
        try {
            XDocument manifest = XDocument.Load(Path.Combine(package.InstalledLocation.Path, "AppxManifest.xml"));
            protocols.AddRange(ReadProtocols(manifest));
            fileTypes.AddRange(ReadFileTypes(manifest));
            return manifest;
        } catch (Exception ex) {
            // protected package folder: the repository below still knows what the package handles
            Trace.WriteLine($"No manifest for {package.Id.FullName}: {ex.Message}");
            return null;
        }
    }

    private static List<string> ReadProtocols(XDocument manifest) =>
        manifest.Descendants()
            .Where(element => element.Name.LocalName == "Protocol")
            .Select(element => element.Attribute("Name")?.Value)
            .OfType<string>()
            .ToList();

    private static List<string> ReadFileTypes(XDocument manifest) =>
        manifest.Descendants()
            .Where(element => element.Name.LocalName == "SupportedFileTypes")
            .Elements()
            .Select(element => element.Value)
            .ToList();
}

/// <summary>
/// The title of a package as the Start menu shows it. <see cref="Package.DisplayName"/> alone is not enough:
/// for some packages it is empty or just the package identity name ("Microsoft.Something"), while the
/// manifest has a localized "ms-resource:" title that Windows can resolve with SHLoadIndirectString.
/// </summary>
internal static partial class UwpDisplayName {
    [System.Runtime.InteropServices.DllImport("shlwapi.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHLoadIndirectString(string source, StringBuilder output, int outputLength, IntPtr reserved);

    /// <summary>Same, for callers that only have the package: the manifest is read here when it is accessible.</summary>
    public static string Resolve(Package package) {
        XDocument? manifest = null;
        try {
            manifest = XDocument.Load(Path.Combine(package.InstalledLocation.Path, "AppxManifest.xml"));
        } catch (Exception) {
            // protected package folder: the package's own DisplayName is all there is
        }
        return Resolve(package, manifest);
    }

    public static string Resolve(Package package, XDocument? manifest) {
        string name = Safe(() => package.DisplayName);
        // an unresolved indirect string: "@{Package_1.0_x64__publisher?ms-resource://Package/Resources/AppName}"
        if (name.TrimStart().StartsWith('@')) {
            string resolvedName = LoadIndirect(name.Trim());
            name = string.IsNullOrWhiteSpace(resolvedName) ? string.Empty : resolvedName;
        }
        if (IsUsable(name, package))
            return name.Trim();

        // the title of the first app of the package, then the title of the package itself
        var candidates = new List<string>();
        if (manifest != null) {
            candidates.AddRange(manifest.Descendants()
                .Where(element => element.Name.LocalName == "VisualElements")
                .Select(element => element.Attribute("DisplayName")?.Value)
                .OfType<string>());
            candidates.AddRange(manifest.Descendants()
                .Where(element => element.Name.LocalName == "DisplayName" && element.Parent?.Name.LocalName == "Properties")
                .Select(element => element.Value));
        }

        foreach (string candidate in candidates) {
            string resolved = candidate.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase)
                ? LoadResource(package.Id.FullName, candidate)
                : candidate;
            if (IsUsable(resolved, package))
                return resolved.Trim();
        }

        // nothing better found: the original value (may still be the identity name, but never empty if avoidable)
        return string.IsNullOrWhiteSpace(name) ? string.Empty : name.Trim();
    }

    private static string LoadResource(string packageFullName, string resource) =>
        // ms-resource:Name, ms-resource:///Resources/Name and ms-resource://Package/Resources/Name are all accepted
        LoadIndirect("@{" + packageFullName + "? " + resource + "}");

    private static string LoadIndirect(string source) {
        var buffer = new StringBuilder(512);
        try {
            int result = SHLoadIndirectString(source, buffer, buffer.Capacity, IntPtr.Zero);
            return result == 0 ? buffer.ToString() : string.Empty;
        } catch (Exception ex) {
            Trace.WriteLine($"Could not resolve {source}: {ex.Message}");
            return string.Empty;
        }
    }

    /// <summary>A real title: not empty, not an unresolved resource and not the package identity name.</summary>
    private static bool IsUsable(string? name, Package package) {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        name = name.Trim();
        if (name.StartsWith("ms-resource:", StringComparison.OrdinalIgnoreCase) || name.StartsWith('@'))
            return false;
        if (string.Equals(name, package.Id.Name, StringComparison.OrdinalIgnoreCase))
            return false;

        // "Vendor.Product" style identity names: dotted, no spaces
        return !IdentityLike().IsMatch(name);
    }

    private static string Safe(Func<string> read) {
        try {
            return read() ?? string.Empty;
        } catch (Exception) {
            return string.Empty;
        }
    }

    [GeneratedRegex(@"^[A-Za-z0-9_\-]+(\.[A-Za-z0-9_\-]+)+$")]
    private static partial Regex IdentityLike();
}
