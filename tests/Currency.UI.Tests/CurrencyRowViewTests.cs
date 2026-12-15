using System.Globalization;
using Avalonia;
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
using Ursa.Controls;

namespace Currency.UI.Tests;

public class CurrencyRowViewTests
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
    public async Task The_Delete_Button_Is_Bound_To_Its_Own_Row_And_No_Menu_Remains()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var rowViews = window.GetVisualDescendants().OfType<CurrencyRowView>().ToList();
            Assert.Equal(viewModel.Rows.Count, rowViews.Count);

            foreach (var (rowView, index) in rowViews.Select((view, index) => (view, index)))
            {
                var root = rowView.FindControl<Grid>("RowRoot")!;
                Assert.Null(root.ContextMenu);   // 二级菜单已移除

                var delete = rowView.FindControl<IconButton>("DeleteButton")!;
                Assert.Same(viewModel.Rows[index].RemoveCommand, delete.Command);

                // 删除是破坏性操作，图标固定为红色（跟随主题的危险色）
                var foreground = Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(delete.Foreground);
                Assert.True(foreground.Color.R > foreground.Color.G && foreground.Color.R > foreground.Color.B,
                    $"delete icon should be red, got {foreground.Color}");
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Every_Row_Shows_Its_Symbol_On_The_Right()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var symbols = window.GetVisualDescendants().OfType<TextBlock>()
                .Where(textBlock => textBlock.Name == "SymbolText")
                .ToList();

            // 默认列表 USD、EUR、JPY、GBP、HKD，符号都和代码不同，全部显示
            Assert.Equal(viewModel.Rows.Count, symbols.Count);
            Assert.Equal(5, symbols.Count);
            Assert.All(symbols, textBlock => Assert.True(textBlock.IsVisible));
            Assert.Equal("$", symbols[0].Text);
            Assert.Equal("€", symbols[1].Text);
            Assert.Equal("¥", symbols[2].Text);
            Assert.Equal("£", symbols[3].Text);
            Assert.Equal("HK$", symbols[4].Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task The_Code_Badge_Fits_Its_Text()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var badges = window.GetVisualDescendants().OfType<Label>()
                .Where(label => label.Theme is not null)
                .ToList();

            // 代码徽标加宽到 72px 之后，USD、GBP 这样三字母的代码不再被截断
            var rowViews = window.GetVisualDescendants().OfType<CurrencyRowView>().ToList();
            Assert.Equal(5, rowViews.Count);
            foreach (var rowView in rowViews)
            {
                var root = rowView.FindControl<Grid>("RowRoot")!;
                var badge = root.Children.OfType<Label>().First();
                Assert.True(badge.Bounds.Width > 0);
                Assert.True(badge.Bounds.Right <= root.Bounds.Width);
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task The_Amount_Box_Has_A_Visible_Fill_And_Padding()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var boxes = window.GetVisualDescendants().OfType<TextBox>()
                .Where(box => box.Name == "AmountBox")
                .ToList();

            Assert.NotEmpty(boxes);
            Assert.All(boxes, box =>
            {
                // 金额框必须有可见底色和内边距，让用户一眼看出这里可以输入
                var fill = Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(box.Background);
                Assert.True(fill.Color.A > 0);
                Assert.True(box.Padding.Left > 0 && box.Padding.Right > 0);
            });
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Base_Mode_Amount_Box_Sits_Right_Next_To_Its_Symbol()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var rowView = window.GetVisualDescendants().OfType<CurrencyRowView>().First();
            var root = rowView.FindControl<Grid>("RowRoot")!;
            var box = rowView.FindControl<TextBox>("AmountBox")!;
            var symbol = rowView.FindControl<TextBlock>("SymbolText")!;

            // 符号在行1 面板内贴右：符号右缘（换算到行根坐标系）= 行右缘 - 6(符号边距) - 32(删除按钮列)
            var symbolRight = symbol.TranslatePoint(new Point(symbol.Bounds.Width, 0), root)!.Value.X;
            Assert.True(Math.Abs(root.Bounds.Width - (symbolRight + 6 + 32)) <= 1,
                $"root={root.Bounds}, symbolRight={symbolRight}");

            // 不同货币符号（$、€、HK$）宽度不同，但所有行的金额输入框右缘必须在同一垂直线上
            var rightEdges = window.GetVisualDescendants().OfType<CurrencyRowView>()
                .Select(view => view.FindControl<TextBox>("AmountBox")!)
                .Select(b => b.TranslatePoint(new Point(b.Bounds.Width, 0), window)!.Value.X)
                .ToList();
            Assert.All(rightEdges, edge => Assert.Equal(rightEdges[0], edge, precision: 1));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task The_Add_Button_Aligns_With_The_Code_Badge()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var addButton = window.GetVisualDescendants().OfType<Button>()
                .First(button => button.IsVisible && Equals(button.Content, viewModel.Strings[StringKeys.AddCurrency]));
            var firstRow = window.GetVisualDescendants().OfType<CurrencyRowView>().First();
            var badge = firstRow.FindControl<Grid>("RowRoot")!.Children.OfType<Label>().First();

            var buttonLeft = addButton.TranslatePoint(new Point(0, 0), window)!.Value.X;
            var badgeLeft = badge.TranslatePoint(new Point(0, 0), window)!.Value.X;

            Assert.Equal(badgeLeft, buttonLeft, precision: 3);
        }
        finally
        {
            window.Close();
        }
    }
}
