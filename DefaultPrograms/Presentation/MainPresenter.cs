using DefaultPrograms.Core;

namespace DefaultPrograms.Presentation;

/// <summary>Connects the main window to the catalog and the defaults service. Knows nothing about WinForms, the registry or UWP.</summary>
public sealed class MainPresenter {
    private readonly IMainView view;
    private readonly IAppCatalog catalog;
    private readonly IAppDefaultsService defaults;
    private readonly IChooseDefaultsLauncher chooser;

    private AppEntry? selected;
    private AppDefaults? current;
    private CancellationTokenSource? refreshCancellation;

    public MainPresenter(IMainView view, IAppCatalog catalog, IAppDefaultsService defaults, IChooseDefaultsLauncher chooser) {
        this.view = view;
        this.catalog = catalog;
        this.defaults = defaults;
        this.chooser = chooser;

        view.Ready += OnReady;
        view.AppSelected += OnAppSelected;
        view.SetAsDefaultRequested += OnSetAsDefaultRequested;
        view.ChooseDefaultsRequested += OnChooseDefaultsRequested;
    }

    private async void OnReady(object? sender, EventArgs e) {
        try {
            await foreach (IReadOnlyList<AppEntry> apps in catalog.GetAppsAsync())
                view.AddApps(apps);
        } catch (Exception ex) {
            view.ShowError(ex.Message);
        }
    }

    private async void OnAppSelected(object? sender, AppEntry app) {
        selected = app;
        await RefreshAsync(app);
    }

    private async void OnSetAsDefaultRequested(object? sender, EventArgs e) {
        AppDefaults? app = current;
        if (app == null)
            return;

        try {
            view.SetBusy("Setting defaults...");
            var progress = new Progress<(int Done, int Total)>(p => view.SetBusy($"Setting defaults... {p.Done} of {p.Total}"));
            SetDefaultsResult result = await defaults.SetAsync(app.States, progress, CancellationToken.None);

            if (result.Failed.Count > 0)
                view.ShowError(FailureMessage.Build(result.Failed));
        } catch (Exception ex) {
            view.ShowError(ex.Message);
        }
        await RefreshAsync(app.App);
    }

    private async void OnChooseDefaultsRequested(object? sender, EventArgs e) {
        AppEntry? app = current?.App;
        if (app == null)
            return;

        chooser.Show(app);
        if (selected == app)
            await RefreshAsync(app);
    }

    /// <summary>Counts how many of the app's defaults it already has; a newer refresh cancels an older one.</summary>
    private async Task RefreshAsync(AppEntry app) {
        refreshCancellation?.Cancel();
        CancellationToken cancellation = (refreshCancellation = new CancellationTokenSource()).Token;

        current = null;
        view.SetBusy("Checking defaults...");
        try {
            AppDefaults appDefaults = await defaults.GetAsync(app, includeDetails: false, cancellation);
            cancellation.ThrowIfCancellationRequested();

            current = appDefaults;
            view.ShowProgram(ToPanel(appDefaults));
        } catch (OperationCanceledException) {
            // another program was selected meanwhile
        } catch (Exception ex) {
            view.ClearProgram();
            view.ShowError(ex.Message);
        }
    }

    private static ProgramPanel ToPanel(AppDefaults appDefaults) {
        bool hasDefaults = appDefaults.Total > 0;
        string status = appDefaults.Total switch {
            0 => "This program has no file types or protocols that can be set.",
            _ when appDefaults.Controlled == appDefaults.Total => "This program has all its defaults.",
            _ when appDefaults.Controlled == 0 => $"This program has none of its {appDefaults.Total} defaults.",
            _ => $"This program has {appDefaults.Controlled} out of {appDefaults.Total} defaults.",
        };

        return new ProgramPanel(
            appDefaults.App.DisplayName,
            appDefaults.App.Description,
            status,
            CanSetAsDefault: hasDefaults && appDefaults.Controlled < appDefaults.Total,
            CanChooseDefaults: hasDefaults);
    }
}
