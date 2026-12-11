using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless;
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

public class MainViewEditingTests
{
    /// <summary>带缓存快照的 USD/EUR 两个币种，汇率 1 USD = 0.5 EUR。</summary>
    private const string StateWithRates = """
        {"schemaVersion":1,"currencies":["USD","EUR"],"baseCurrency":"USD","baseAmount":"1","ratesCache":{"sourceId":"exchange-rate-api-open","baseCurrency":"USD","asOfUtc":"2026-12-10T00:02:32.0000000+00:00","fetchedUtc":"2026-12-10T08:30:00.0000000+00:00","rates":{"USD":"1","EUR":"0.5"}}}
        """;

    private static async Task<(MainViewModel ViewModel, Window Window)> CreateAsync()
    {
        var services = AppServices.Create(
            new JsonStateStore(StateWithRates),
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
    public async Task Typing_In_A_Row_Makes_It_The_Base_And_Updates_The_Others()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var boxes = window.GetVisualDescendants().OfType<TextBox>()
                .Where(box => box.Name == "AmountBox")
                .ToList();
            Assert.Equal(2, boxes.Count);
            Assert.Equal("0.5000", viewModel.Rows[1].AmountText);   // 1 USD = 0.5 EUR

            // 聚焦第二行并输入
            var target = boxes[1];
            target.Focus();
            Dispatcher.UIThread.RunJobs();
            target.Text = "14";
            Dispatcher.UIThread.RunJobs();

            // 输入中的那一行不被改写
            Assert.Equal("14", viewModel.Rows[1].AmountText);
            // 其余行实时换算
            Assert.Equal("EUR", viewModel.Rows[1].Currency.Code);
            Assert.True(viewModel.Rows[1].IsBase);
            Assert.Equal("1 EUR = 2.000 USD", viewModel.Rows[0].RateText);
            Assert.Equal("28.00", viewModel.Rows[0].AmountText);    // 14 EUR = 28 USD

            // 失焦后补全格式：把焦点移到第一行
            boxes[0].Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("14.00", viewModel.Rows[1].AmountText);
        }
        finally
        {
            window.Close();
        }
    }
}
