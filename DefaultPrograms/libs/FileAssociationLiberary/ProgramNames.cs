using System.Diagnostics;

namespace FileAssociationLibrary;

/// <summary>Readable names of programs.</summary>
internal static class ProgramNames {
    /// <summary>
    /// The program's file description ("Notepad"), else its file name. Empty when the program cannot be found.
    /// Returns the input itself when no program path can be extracted from it.
    /// </summary>
    public static string GetFriendlyName(string command) {
        if (string.IsNullOrEmpty(command))
            return string.Empty;

        string? path = FileAssociationManager.CleanExePath(command);
        if (string.IsNullOrEmpty(path))
            return command;

        try {
            if (!File.Exists(path))
                return command == "\"%1\" %*" ? "Windows Application" : string.Empty;

            string? description = FileVersionInfo.GetVersionInfo(path).FileDescription;
            return !string.IsNullOrEmpty(description) ? description : Path.GetFileName(path);
        } catch {
            Trace.WriteLine("GetFriendlyName: Couldn't find name of: " + command);
            return File.Exists(path) ? Path.GetFileName(path) : string.Empty;
        }
    }
}
