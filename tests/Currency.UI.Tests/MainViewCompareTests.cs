using System.Globalization;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Currency.Core.Currencies;
using Currency.Core.Logging;
using Currency.Presentation;
using Currency.Presentation.Localization;
using Currency.Presentation.ViewModels;
using Currency.UI.Views;

namespace Currency.UI.Tests;

public class MainViewCompareTests
{
    private const string StateWithRates = """
        {"schemaVersion":1,"currencies":["CNY","USD","JPY","EUR"],"baseCurrency":"CNY","baseAmount":"1","ratesCache":{"sourceId":"exchange-rate-api-open","baseCurrency":"USD","asOfUtc":"2026-12-10T00:02:32.0000000+00:00","fetchedUtc":"2026-12-10T08:30:00.0000000+00:00","rates":{"USD":"1","CNY":"7","JPY":"100","EUR":"0.5"}}}
        """;

    private static async Task<(MainViewModel ViewModel, Window Window)> CreateAsync(double width = 480)
    {
        var services = AppServices.Create(
            new JsonStateStore(StateWithRates),
            NullAppLogger.Instance,
            AppLanguage.English,
            CultureInfo.GetCultureInfo("en-US"),
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero)),
            new NotFoundHandler());
        await services.MainViewModel.Initialization;

        var window = new Window { Width = width, Height = 720, Content = new MainView { DataContext = services.MainViewModel } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (services.MainViewModel, window);
    }

    [AvaloniaFact]
    public async Task Compare_Mode_Hides_Target_Input_And_Marks_The_Cheapest_Row()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            viewModel.SetCompareMode(true);
            Dispatcher.UIThread.RunJobs();

            var boxes = window.GetVisualDescendants().OfType<TextBox>()
                .Where(box => box.Name == "AmountBox" && box.IsVisible)
                .ToList();
            Assert.Equal(3, boxes.Count);   // CNY 目标行没有金额框

            var jpyRow = viewModel.Rows.Single(row => row.Currency.Code == "JPY");
            jpyRow.AmountText = "700";
            Dispatcher.UIThread.RunJobs();

            var rowViews = window.GetVisualDescendants().OfType<CurrencyRowView>().ToList();
            var jpyView = rowViews.Single(view => ReferenceEquals(view.DataContext, jpyRow));
            Assert.Contains("cheapest", jpyView.FindControl<Grid>("RowRoot")!.Classes);
            Assert.Equal("CN¥ 49.00", jpyRow.ConvertedText);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Target_Row_Shows_Empty_Amount_Column_And_Full_Hint_In_Rate_Line()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            viewModel.SetCompareMode(true);
            Dispatcher.UIThread.RunJobs();

            var targetRow = viewModel.Rows.Single(row => row.IsCompareTarget);
            var targetView = window.GetVisualDescendants().OfType<CurrencyRowView>()
                .Single(view => ReferenceEquals(view.DataContext, targetRow));

            // 目标行与普通未输入行均不显示输入框或预填「—」
            Assert.DoesNotContain(targetView.GetVisualDescendants().OfType<TextBox>(),
                box => box.Name == "AmountBox" && box.IsVisible);
            Assert.DoesNotContain(targetView.GetVisualDescendants().OfType<TextBlock>(),
                block => Grid.GetColumn(block) == 4 && block.IsVisible && block.Text == "—");

            var rateText = targetView.GetVisualDescendants().OfType<TextBlock>()
                .Single(block => block.Classes.Contains("rate"));
            Assert.Equal("Comparison target", rateText.Text);

            var badges = window.GetVisualDescendants().OfType<Label>()
                .Where(label => label.IsVisible && Equals(label.Content, viewModel.Strings[StringKeys.TargetBadge]))
                .ToList();
            var badge = Assert.Single(badges);
            Assert.True(targetView.IsVisualAncestorOf(badge));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Target_Badge_Right_Edge_Aligns_With_Amount_Boxes()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            viewModel.SetCompareMode(true);
            Dispatcher.UIThread.RunJobs();

            var badge = window.GetVisualDescendants().OfType<Label>()
                .Single(label => label.IsVisible && Equals(label.Content, viewModel.Strings[StringKeys.TargetBadge]));
            var badgeRight = badge.TranslatePoint(new Point(badge.Bounds.Width, 0), window)!.Value.X;

            var boxRightEdges = window.GetVisualDescendants().OfType<TextBox>()
                .Where(box => box.Name == "AmountBox" && box.IsVisible)
                .Select(box => box.TranslatePoint(new Point(box.Bounds.Width, 0), window)!.Value.X)
                .ToList();

            Assert.NotEmpty(boxRightEdges);
            Assert.All(boxRightEdges, edge => Assert.Equal(edge, badgeRight, precision: 1));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Mode_Switch_Aligns_With_Add_Button_And_Toggles_Active_Pill()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var addButton = window.GetVisualDescendants().OfType<Button>()
                .First(button => button.IsVisible && Equals(button.Content, viewModel.Strings[StringKeys.AddCurrency]));
            var modeTabs = window.GetVisualDescendants().OfType<TabControl>()
                .Single(tabs => tabs.Name == "ModeTabs");

            var addLeft = addButton.TranslatePoint(new Point(0, 0), window)!.Value.X;
            var switchLeft = modeTabs.TranslatePoint(new Point(0, 0), window)!.Value.X;
            Assert.Equal(addLeft, switchLeft, precision: 1);

            // 原生 Tab 切换：索引 0 为等值换算，1 为折算比价
            Assert.Equal(0, modeTabs.SelectedIndex);
            modeTabs.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            Assert.True(viewModel.IsCompareMode);
            Assert.True(viewModel.Rows[0].IsCompareTarget);

            modeTabs.SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            Assert.False(viewModel.IsCompareMode);
            Assert.Equal(2, modeTabs.ItemCount);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Compare_Target_Flyout_Lists_All_Row_Currencies()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            viewModel.SetCompareMode(true);
            Dispatcher.UIThread.RunJobs();

            var button = window.GetVisualDescendants().OfType<Button>()
                .Single(b => b.Name == "CompareTargetButton");
            Assert.True(button.IsVisible);

            // 真实点击路径：鼠标按下/抬起应打开 flyout
            var clickPoint = button.TranslatePoint(
                new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
            window.MouseDown(clickPoint, MouseButton.Left);
            window.MouseUp(clickPoint, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            var flyout = Assert.IsType<MenuFlyout>(button.Flyout);
            Assert.True(flyout.IsOpen, $"点击后 flyout 未打开：{clickPoint}");
            Assert.Equal(viewModel.Rows.Count, flyout.Items.Count);

            // 展示层：popup 的 MenuFlyoutPresenter 实际物化的菜单容器数量
            var popup = flyout switch
            {
                PopupFlyoutBase popupFlyout => popupFlyout.Popup,
                _ => null,
            };
            Assert.True(popup is not null, "popup is null while flyout is open");
            var presenter = Assert.IsType<MenuFlyoutPresenter>(popup.Child);
            Assert.Equal(viewModel.Rows.Count, presenter.ItemCount);
            var realized = presenter.GetRealizedContainers().OfType<MenuItem>().ToList();
            Assert.Equal(viewModel.Rows.Count, realized.Count);

            // 菜单项文本与命令绑定正确
            Assert.Equal(viewModel.Rows.Select(row => $"{row.Currency.Code} · {row.DisplayName}"),
                realized.Select(item => (string?)item.Header));
            Assert.All(realized, item => Assert.Same(viewModel.SetCompareTargetCommand, item.Command));

            flyout.Hide();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Compare_Target_Flyout_Refreshes_When_Currencies_Change()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            viewModel.SetCompareMode(true);
            Dispatcher.UIThread.RunJobs();

            var button = window.GetVisualDescendants().OfType<Button>()
                .Single(b => b.Name == "CompareTargetButton");
            var flyout = Assert.IsType<MenuFlyout>(button.Flyout);

            // 先打开一次，让 popup 与 presenter 创建完成
            flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            flyout.Hide();
            Dispatcher.UIThread.RunJobs();

            // 币种列表变化后重新打开，菜单应包含新币种
            viewModel.AddCurrency(CurrencyCatalog.Find("GBP")!);
            var child = flyout switch
            {
                PopupFlyoutBase popupFlyout => popupFlyout.Popup.Child,
                _ => null,
            };
            var presenter = Assert.IsType<MenuFlyoutPresenter>(child);
            Assert.Equal(viewModel.Rows.Count, presenter.ItemCount);
            flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(viewModel.Rows.Count, presenter.GetRealizedContainers().Count());
            Assert.Contains(presenter.GetRealizedContainers().OfType<MenuItem>(),
                item => Equals(item.CommandParameter, "GBP"));

            flyout.Hide();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Compare_Mode_Fits_Within_The_Minimum_Window_Width()
    {
        var (viewModel, window) = await CreateAsync(width: 360);
        try
        {
            viewModel.SetCompareMode(true);
            Dispatcher.UIThread.RunJobs();

            var rowView = window.GetVisualDescendants().OfType<CurrencyRowView>()
                .Single(view => ((CurrencyRowViewModel)view.DataContext!).Currency.Code == "USD");
            var root = rowView.FindControl<Grid>("RowRoot")!;
            var box = rowView.FindControl<TextBox>("AmountBox")!;
            var converted = rowView.FindControl<TextBlock>("ConvertedText")!;
            var more = rowView.FindControl<Control>("DeleteButton")!;
            var name = rowView.FindControl<TextBlock>("CurrencyNameText")!;

            Assert.True(box.Bounds.Right <= root.Bounds.Width + 1);
            Assert.True(converted.Bounds.Right <= root.Bounds.Width + 1);
            Assert.True(more.Bounds.Right <= root.Bounds.Width + 1);
            // 名称列在 360px 下约 31px（手柄列占 16px 后由省略号截断兜底），宽于 25 即可读
            Assert.True(name.Bounds.Width > 25);

            // 折算值独占输入框下方一行，不再与金额框并排挤占宽度（坐标统一换算到行根容器）
            var boxBottom = box.TranslatePoint(new Point(0, box.Bounds.Height), root)!.Value.Y;
            var convertedTop = converted.TranslatePoint(new Point(0, 0), root)!.Value.Y;
            Assert.True(convertedTop >= boxBottom - 1,
                $"ConvertedText top {convertedTop} should be below AmountBox bottom {boxBottom}");

            // 360px 英文模式下，模式栏最右侧的目标币种下拉按钮右缘不超出窗口
            var targetButton = window.GetVisualDescendants().OfType<Button>()
                .Single(button => button.Name == "CompareTargetButton");
            var targetButtonRight = targetButton.TranslatePoint(new Point(targetButton.Bounds.Width, 0), window)!.Value.X;
            Assert.True(targetButtonRight <= window.Bounds.Width + 1,
                $"CompareTargetButton right edge {targetButtonRight} exceeds window width {window.Bounds.Width}");

            // 产生最省行后，最省徽标移至汇率行，不挤压币种名称列
            var usdRow = viewModel.Rows.Single(row => row.Currency.Code == "USD");
            usdRow.AmountText = "14";
            Dispatcher.UIThread.RunJobs();

            var cheapestView = window.GetVisualDescendants().OfType<CurrencyRowView>()
                .Single(view => ((CurrencyRowViewModel)view.DataContext!).IsCheapest);
            var cheapestName = cheapestView.FindControl<TextBlock>("CurrencyNameText")!;
            // 手柄列占 16px 后名称列约 31px，由省略号截断兜底，宽于 25 即可读
            Assert.True(cheapestName.Bounds.Width > 25,
                $"Cheapest row CurrencyNameText width {cheapestName.Bounds.Width} should be > 25");
        }
        finally
        {
            window.Close();
        }
    }
}
