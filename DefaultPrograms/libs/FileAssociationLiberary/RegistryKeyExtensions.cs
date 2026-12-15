using System.Diagnostics;
using Microsoft.Win32;

namespace FileAssociationLibrary;

/// <summary>Null-tolerant registry helpers: a missing key or value is a normal result, not an error.</summary>
public static class RegistryKeyExtensions {
    public static RegistryKey? TryOpenSubKey(this RegistryKey? key, string? subKey) {
        if (key == null || subKey == null)
            return null;

        try {
            return key.OpenSubKey(subKey);
        } catch (Exception ex) {
            Trace.WriteLine($"TryOpenSubKey: {subKey}: {ex.Message}");
            return null;
        }
    }

    /// <summary>Reads a string value; pass <see cref="string.Empty"/> for the key's default value.</summary>
    public static string? TryGetValue(this RegistryKey? key, string? name) =>
        key?.GetValue(name) as string;

    public static object? TryGetValue(this RegistryKey? key, string name, object? defaultValue) =>
        key?.GetValue(name, defaultValue);
}
