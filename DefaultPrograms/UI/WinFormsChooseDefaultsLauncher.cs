using DefaultPrograms.Core;
using DefaultPrograms.Presentation;

namespace DefaultPrograms.UI;

/// <summary>Shows <see cref="ChooseDefaultsForm"/> as a modal dialog.</summary>
internal sealed class WinFormsChooseDefaultsLauncher : IChooseDefaultsLauncher {
    private readonly IAppDefaultsService defaults;

    public WinFormsChooseDefaultsLauncher(IAppDefaultsService defaults) {
        this.defaults = defaults;
    }

    public void Show(AppEntry app) {
        using var form = new ChooseDefaultsForm(app);
        _ = new ChooseDefaultsPresenter(form, defaults, app);
        form.ShowDialog();
    }
}
