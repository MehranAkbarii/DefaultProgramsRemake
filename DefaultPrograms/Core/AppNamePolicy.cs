namespace DefaultPrograms.Core;

/// <summary>The one place that decides how app names are presented.</summary>
public static class AppNamePolicy {
    public static string Normalize(string name) {
        string trimmed = name.Trim();
        if (trimmed.Equals("mspaint.exe", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("mspaint", StringComparison.OrdinalIgnoreCase))
            return "Paint";

        if (trimmed.Equals("App.ab34118555495193", StringComparison.OrdinalIgnoreCase))
            return "Windows Subsystem for Linux";

        return name == "Windows Media Player" ? "Media Player" : name;
    }
}
