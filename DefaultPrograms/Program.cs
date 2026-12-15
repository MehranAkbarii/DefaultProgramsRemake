using DefaultPrograms.Core;
using DefaultPrograms.Infrastructure;
using DefaultPrograms.Presentation;
using DefaultPrograms.UI;

namespace DefaultPrograms {
    internal static class Program {
        /// <summary>
        /// Composition root: the only place that knows every concrete class.
        /// Dependencies point inwards: UI and Infrastructure depend on Core/Presentation, never the other way round.
        /// </summary>
        [STAThread]
        static void Main() {
            // what ApplicationConfiguration.Initialize() did on .NET 8 (DPI awareness is declared in app.manifest)
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // all blocking registry / package / SetUserFTA work runs on this one background thread
            using var worker = new StaThreadExecutor();

            IAppCatalog catalog = new AppCatalog(new IAppSource[] {
                new UwpAppSource(new UwpPackageReader(), worker),
                new RegisteredProgramSource(worker),
                new BrowserAppSource(),
            });
            IAppDefaultsService defaults = new AppDefaultsService(
                catalog,
                new LibraryAssociationDetailsProvider(worker),
                new SetUserFtaDefaultsWriter(worker));

            var window = new MainForm();
            _ = new MainPresenter(window, catalog, defaults, new WinFormsChooseDefaultsLauncher(defaults));

            Application.Run(window);
        }
    }
}
