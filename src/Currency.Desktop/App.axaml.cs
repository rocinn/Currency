using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Currency.Core.Logging;
using Currency.Core.State;
using Currency.Desktop.Platform;
using Currency.UI;

namespace Currency.Desktop;

public partial class App : CurrencyAppBase
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var dataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Currency");
            IAppStateStore store = new FileStateStore(Path.Combine(dataDirectory, "state.json"));
            IAppLogger logger = new FileAppLogger(Path.Combine(dataDirectory, "logs"));

            InitializeCurrency(store, logger);
            desktop.MainWindow = new MainWindow { DataContext = Main };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
