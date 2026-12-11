using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Currency.Core.Logging;
using Currency.Core.State;
using Currency.Presentation;
using Currency.Presentation.Localization;
using Currency.Presentation.ViewModels;
using Currency.UI.Views;
using Ursa.Controls;

namespace Currency.UI.Tests;

public class MainViewBannerTests
{
    [AvaloniaFact]
    public async Task An_Offline_Start_Shows_The_Error_Banner_And_Keeps_The_Rows()
    {
        var services = AppServices.Create(
            new InMemoryStateStore(),
            NullAppLogger.Instance,
            AppLanguage.English,
            CultureInfo.GetCultureInfo("en-US"),
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero)),
            new NotFoundHandler());     // 所有请求都 404，两个来源都失败
        await services.MainViewModel.Initialization;

        var window = new Window { Content = new MainView { DataContext = services.MainViewModel } };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            // 红色横幅要真的显示出来
            var banners = window.GetVisualDescendants().OfType<Banner>().ToList();
            Assert.NotEmpty(banners);
            Assert.Contains(banners, banner => banner.IsVisible);
            Assert.Equal(
                "Unable to get exchange rates. Try again later.",
                services.MainViewModel.ErrorBannerText);

            // 列表照常显示，金额列是「—」
            Assert.Equal(5, services.MainViewModel.Rows.Count);
            Assert.Equal("—", services.MainViewModel.Rows[1].AmountText);
            Assert.Equal("No exchange rates yet", services.MainViewModel.StatusText);
        }
        finally
        {
            window.Close();
        }
    }
}
