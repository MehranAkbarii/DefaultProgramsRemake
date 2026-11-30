using DefaultPrograms.Core;

namespace DefaultPrograms.Presentation;

/// <summary>What the right-hand side of the window shows for the selected program.</summary>
/// <param name="Status">e.g. "This program has 3 out of 12 defaults".</param>
public sealed record ProgramPanel(string Name, string Description, string Status, bool CanSetAsDefault, bool CanChooseDefaults);

/// <summary>The "Set Default Programs" window. No logic lives behind it.</summary>
public interface IMainView {
    /// <summary>The window is ready to be filled.</summary>
    event EventHandler? Ready;

    event EventHandler<AppEntry>? AppSelected;
    event EventHandler? SetAsDefaultRequested;
    event EventHandler? ChooseDefaultsRequested;

    void AddApps(IReadOnlyList<AppEntry> apps);

    /// <summary>Shows the program and ends any busy state.</summary>
    void ShowProgram(ProgramPanel panel);

    /// <summary>Hides the program panel and ends any busy state.</summary>
    void ClearProgram();

    /// <summary>Disables the panel and shows the message while work is running.</summary>
    void SetBusy(string message);

    void ShowError(string message);
}
