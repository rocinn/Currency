using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Currency.Core.Logging;
using Currency.Core.State;
using Currency.Presentation;
using Currency.Presentation.Localization;
using Currency.Presentation.ViewModels;
using Currency.UI.Views;

namespace Currency.UI.Tests;

public class MainViewShortcutTests
{
    private static async Task<(MainViewModel ViewModel, Window Window)> CreateAsync()
    {
        var services = AppServices.Create(
            new InMemoryStateStore(),
            NullAppLogger.Instance,
            AppLanguage.English,
            CultureInfo.GetCultureInfo("en-US"),
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero)),
            new NotFoundHandler());
        await services.MainViewModel.Initialization;

        var window = new Window { Content = new MainView { DataContext = services.MainViewModel } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (services.MainViewModel, window);
    }

    [AvaloniaFact]
    public async Task Ctrl_F_Opens_The_Add_Dialog()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var raised = 0;
            viewModel.AddCurrencyRequested += (_, _) => raised++;

            window.KeyPress(Key.F, RawInputModifiers.Control, PhysicalKey.F, null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, raised);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task F5_Triggers_A_Refresh()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var refreshed = 0;
            viewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.IsRefreshing)) refreshed++;
            };

            window.KeyPress(Key.F5, RawInputModifiers.None, PhysicalKey.F5, null);
            Dispatcher.UIThread.RunJobs();

            Assert.True(refreshed > 0);
        }
        finally
        {
            window.Close();
        }
    }
}
