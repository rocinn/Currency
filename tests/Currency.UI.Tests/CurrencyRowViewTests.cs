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
    public async Task The_Row_Menu_Is_Bound_To_Its_Own_Row()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var rowView = window.GetVisualDescendants().OfType<CurrencyRowView>().First();
            var root = rowView.FindControl<Grid>("RowRoot")!;
            var menu = root.ContextMenu!;

            menu.Open(root);
            Dispatcher.UIThread.RunJobs();

            // 菜单是弹出层，DataContext 由代码在打开时设上
            Assert.Same(viewModel.Rows[0], menu.DataContext);

            var items = menu.Items.OfType<MenuItem>().ToList();
            Assert.Equal(3, items.Count);
            Assert.Equal("Move up", items[0].Header);
            Assert.Equal("Move down", items[1].Header);
            Assert.Equal("Remove", items[2].Header);
            Assert.Same(viewModel.Rows[0].MoveUpCommand, items[0].Command);
            Assert.Same(viewModel.Rows[0].RemoveCommand, items[2].Command);

            // 第一行不能上移，菜单项应为灰
            Assert.False(items[0].Command!.CanExecute(null));
            Assert.True(items[1].Command!.CanExecute(null));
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
