using System.Globalization;
using Avalonia;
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

namespace Currency.UI.Tests;

public class MainViewSmokeTests
{
    /// <summary>一个离线的、带着默认六个币种的 ViewModel。</summary>
    private static async Task<MainViewModel> CreateOfflineViewModelAsync()
    {
        var services = AppServices.Create(
            new InMemoryStateStore(),
            NullAppLogger.Instance,
            AppLanguage.English,
            CultureInfo.GetCultureInfo("en-US"),
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero)),
            new NotFoundHandler());
        await services.MainViewModel.Initialization;
        return services.MainViewModel;
    }

    [AvaloniaFact]
    public async Task MainView_Renders_One_Amount_Box_Per_Row()
    {
        var viewModel = await CreateOfflineViewModelAsync();
        var window = new Window { Content = new MainView { DataContext = viewModel } };

        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            var boxes = window.GetVisualDescendants().OfType<TextBox>()
                .Where(box => box.Name == "AmountBox")
                .ToList();

            Assert.Equal(viewModel.Rows.Count, boxes.Count);
            Assert.Equal(5, boxes.Count);
            Assert.Contains(window.GetVisualDescendants().OfType<HyperlinkButton>(), button => !button.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Source_Bar_Sticks_To_The_Window_Bottom_Even_When_The_List_Overflows()
    {
        var viewModel = await CreateOfflineViewModelAsync();
        var window = new Window { Width = 480, Height = 720, Content = new MainView { DataContext = viewModel } };

        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            var sourceBar = window.GetVisualDescendants().OfType<Border>()
                .First(border => Grid.GetRow(border) == 4);

            // 少量行时来源行就应贴住窗口底
            var bottom = sourceBar.TranslatePoint(new Point(0, sourceBar.Bounds.Height), window)!.Value.Y;
            Assert.Equal(window.Bounds.Height, bottom, precision: 1);

            // 币种多到列表溢出出现滚动条时，来源行仍贴住窗口底
            foreach (var code in new[] { "KRW", "SGD", "THB", "VND", "MYR", "PHP", "RUB", "TRY" })
            {
                if (Currency.Core.Currencies.CurrencyCatalog.Find(code) is { } currency)
                    viewModel.AddCurrency(currency);
            }
            Dispatcher.UIThread.RunJobs();

            var bottomAfter = sourceBar.TranslatePoint(new Point(0, sourceBar.Bounds.Height), window)!.Value.Y;
            Assert.Equal(window.Bounds.Height, bottomAfter, precision: 1);
        }
        finally
        {
            window.Close();
        }
    }
}
