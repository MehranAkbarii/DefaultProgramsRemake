using DefaultPrograms.Core;

namespace DefaultPrograms.Presentation;

/// <summary>What the user left checked and unchecked when pressing Save.</summary>
public sealed record DefaultsSelection(IReadOnlyList<AssociationState> Checked, IReadOnlyList<AssociationState> Unchecked);

/// <summary>The "Set Program Associations" dialog.</summary>
public interface IChooseDefaultsView {
    event EventHandler? Ready;

    /// <summary>The user pressed Save; carries the associations that are checked and the ones that are not.</summary>
    event EventHandler<DefaultsSelection>? SaveRequested;

    /// <summary>Shows the associations; the ones the app already is the default for are checked; unchecking one of those removes the default.</summary>
    void ShowStates(IReadOnlyList<AssociationState> states);

    void SetBusy(string? message);
    void ShowError(string message);
    void CloseView();
}
