using DefaultPrograms.Core;

namespace DefaultPrograms.Presentation;

/// <summary>Opens the dialog where the user picks which defaults to set for an app.</summary>
public interface IChooseDefaultsLauncher {
    /// <summary>Returns when the dialog is closed.</summary>
    void Show(AppEntry app);
}
