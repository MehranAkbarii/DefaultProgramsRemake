using DefaultPrograms.Core;

namespace DefaultPrograms.Presentation;

/// <summary>Lets the user check the file types and protocols an app should become the default for.</summary>
public sealed class ChooseDefaultsPresenter {
    private readonly IChooseDefaultsView view;
    private readonly IAppDefaultsService defaults;
    private readonly AppEntry app;

    public ChooseDefaultsPresenter(IChooseDefaultsView view, IAppDefaultsService defaults, AppEntry app) {
        this.view = view;
        this.defaults = defaults;
        this.app = app;

        view.Ready += OnReady;
        view.SaveRequested += OnSaveRequested;
    }

    private async void OnReady(object? sender, EventArgs e) {
        view.SetBusy("Loading...");
        try {
            AppDefaults appDefaults = await defaults.GetAsync(app, includeDetails: true, CancellationToken.None);
            view.ShowStates(appDefaults.States);
            view.SetBusy(null);
        } catch (Exception ex) {
            view.SetBusy(null);
            view.ShowError(ex.Message);
        }
    }

    private async void OnSaveRequested(object? sender, DefaultsSelection selection) {
        try {
            view.SetBusy("Saving...");
            var progress = new Progress<(int Done, int Total)>(p => view.SetBusy($"Saving... {p.Done} of {p.Total}"));
            SetDefaultsResult result = await defaults.ApplyAsync(selection.Checked, selection.Unchecked, progress, CancellationToken.None);

            if (result.Failed.Count > 0) {
                view.SetBusy(null);
                view.ShowError(FailureMessage.Build(result.Failed));
                return;
            }
            view.CloseView();
        } catch (Exception ex) {
            view.SetBusy(null);
            view.ShowError(ex.Message);
        }
    }
}
