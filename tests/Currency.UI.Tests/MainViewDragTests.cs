using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Currency.Core.Logging;
using Currency.Presentation;
using Currency.Presentation.Localization;
using Currency.Presentation.ViewModels;
using Currency.UI.Views;

namespace Currency.UI.Tests;

/// <summary>插入点换算纯函数，不依赖界面。</summary>
public class RowDragMathTests
{
    [Theory]
    [InlineData(0, 10, 72, 10)]      // 上半区 → 该行之前
    [InlineData(35.9, 10, 72, 10)]
    [InlineData(36, 10, 72, 11)]     // 下半区 → 该行之后
    [InlineData(71, 10, 72, 11)]
    public void Insertion_Index_Follows_Pointer_Half(double y, int rowIndex, double rowHeight, int expected)
    {
        Assert.Equal(expected, RowDragMath.GetInsertionIndex(rowIndex, y, rowHeight));
    }

    [Theory]
    [InlineData(2, 2, null)]    // 自己上缘：原地放回
    [InlineData(2, 3, null)]    // 自己下缘：原地放回
    [InlineData(2, 0, 0)]       // 前插
    [InlineData(2, 4, 3)]       // 后插/追加：拖走自身后序列前移一位
    public void To_Move_Index_Handles_No_Op_And_Shift(int oldIndex, int insertionIndex, int? expected)
    {
        Assert.Equal(expected, RowDragMath.ToMoveIndex(oldIndex, insertionIndex));
    }
}

/// <summary>手柄可见性、指示线与合成拖拽事件的界面测试。</summary>
public class MainViewDragTests
{
    private const string StateWithRates = """
        {"schemaVersion":1,"currencies":["CNY","USD","JPY","EUR"],"baseCurrency":"CNY","baseAmount":"1","ratesCache":{"sourceId":"exchange-rate-api-open","baseCurrency":"USD","asOfUtc":"2026-12-10T00:02:32.0000000+00:00","fetchedUtc":"2026-12-10T08:30:00.0000000+00:00","rates":{"USD":"1","CNY":"7","JPY":"100","EUR":"0.5"}}}
        """;

    private static async Task<(MainViewModel ViewModel, Window Window)> CreateAsync()
    {
        var services = AppServices.Create(
            new JsonStateStore(StateWithRates),
            NullAppLogger.Instance,
            AppLanguage.English,
            System.Globalization.CultureInfo.GetCultureInfo("en-US"),
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero)),
            new NotFoundHandler());
        await services.MainViewModel.Initialization;

        var window = new Window { Width = 480, Height = 720, Content = new MainView { DataContext = services.MainViewModel } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (services.MainViewModel, window);
    }

    private static CurrencyRowView RowView(Window window, string code) =>
        window.GetVisualDescendants().OfType<CurrencyRowView>()
            .Single(view => ((CurrencyRowViewModel)view.DataContext!).Currency.Code == code);

    private static Grid RowRoot(Window window, string code) =>
        RowView(window, code).FindControl<Grid>("RowRoot")!;

    private static DataTransfer MakeTransfer(string code)
    {
        var transfer = new DataTransfer();
        transfer.Add(DataTransferItem.Create(RowDragController.RowFormat, code));
        return transfer;
    }

    /// <summary>对行根 Grid 合成冒泡拖拽事件；location 是相对该行的指针坐标。</summary>
    private static DragEventArgs DragArgs(RoutedEvent<DragEventArgs> routedEvent, Interactive target, Point location, string draggedCode) =>
        new(routedEvent, MakeTransfer(draggedCode), target, location, KeyModifiers.None);

    [AvaloniaFact]
    public async Task Grip_Is_Hidden_On_The_Compare_Target_Row()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var targetGrip = RowView(window, "CNY").FindControl<Border>("DragHandle")!;
            var normalGrip = RowView(window, "USD").FindControl<Border>("DragHandle")!;
            Assert.True(targetGrip.IsVisible);   // 等值模式全部可见
            Assert.True(normalGrip.IsVisible);

            viewModel.SetCompareMode(true);
            Dispatcher.UIThread.RunJobs();

            Assert.False(targetGrip.IsVisible);   // 目标行钉在第一行，不可拖
            Assert.True(normalGrip.IsVisible);

            viewModel.SetCompareMode(false);
            Dispatcher.UIThread.RunJobs();
            Assert.True(targetGrip.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Drag_Over_Shows_Insertion_Line_By_Pointer_Half()
    {
        var (_, window) = await CreateAsync();
        try
        {
            var usdRoot = RowRoot(window, "USD");   // 第 2 行（索引 1）
            var usdView = RowView(window, "USD");
            var height = usdRoot.Bounds.Height;

            // 拖 EUR（末行）悬停 USD 下半区 → 插到 USD 之后：高亮 USD 下缘
            usdRoot.RaiseEvent(DragArgs(DragDrop.DragOverEvent, usdRoot, new Point(10, height - 5), "EUR"));
            Dispatcher.UIThread.RunJobs();
            Assert.True(usdView.FindControl<Border>("InsertLineBottom")!.IsVisible);
            Assert.False(usdView.FindControl<Border>("InsertLineTop")!.IsVisible);

            // 上半区 → 插到 USD 之前：高亮 USD 上缘
            usdRoot.RaiseEvent(DragArgs(DragDrop.DragOverEvent, usdRoot, new Point(10, 5), "EUR"));
            Dispatcher.UIThread.RunJobs();
            Assert.True(usdView.FindControl<Border>("InsertLineTop")!.IsVisible);
            Assert.False(usdView.FindControl<Border>("InsertLineBottom")!.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Drag_Over_Own_Row_Shows_No_Line_But_Allows_Drop()
    {
        var (_, window) = await CreateAsync();
        try
        {
            var usdRoot = RowRoot(window, "USD");
            var usdView = RowView(window, "USD");

            // 拖 USD 悬停自己下半区（k = oldIndex + 1）→ 原地放回：不画线但 DragEffects 仍是 Move
            var args = DragArgs(DragDrop.DragOverEvent, usdRoot, new Point(10, usdRoot.Bounds.Height - 5), "USD");
            usdRoot.RaiseEvent(args);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(DragDropEffects.Move, args.DragEffects);
            Assert.False(usdView.FindControl<Border>("InsertLineTop")!.IsVisible);
            Assert.False(usdView.FindControl<Border>("InsertLineBottom")!.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Drop_Reorders_Rows_And_Clears_The_Line()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            var usdRoot = RowRoot(window, "USD");

            // 拖 EUR 放到 USD 上半区：k=1，oldIndex=3 → newIndex=1
            usdRoot.RaiseEvent(DragArgs(DragDrop.DragOverEvent, usdRoot, new Point(10, 5), "EUR"));
            usdRoot.RaiseEvent(DragArgs(DragDrop.DropEvent, usdRoot, new Point(10, 5), "EUR"));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(["CNY", "EUR", "USD", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));
            var usdView = RowView(window, "USD");
            Assert.False(usdView.FindControl<Border>("InsertLineTop")!.IsVisible);
            Assert.False(usdView.FindControl<Border>("InsertLineBottom")!.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Drop_Below_The_Last_Row_Appends_To_The_End()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            // 拖 JPY（索引 2）放到列表末尾之后（指针不在任何行上）：k=4 → newIndex=3
            var scrollViewer = window.GetVisualDescendants().OfType<ScrollViewer>()
                .First(viewer => viewer.Name == "RowsScrollViewer");
            scrollViewer.RaiseEvent(DragArgs(DragDrop.DropEvent, scrollViewer, new Point(10, 100), "JPY"));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(["CNY", "USD", "EUR", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Compare_Mode_Rejects_Insertion_Above_The_Target_Row()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            viewModel.SetCompareMode(true);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(row => row.Currency.Code));

            var cnyRoot = RowRoot(window, "CNY");   // 目标行
            var cnyView = RowView(window, "CNY");

            // 拖 EUR 到目标行上半区（k=0）：无效位置 → None 且不画线
            var args = DragArgs(DragDrop.DragOverEvent, cnyRoot, new Point(10, 5), "EUR");
            cnyRoot.RaiseEvent(args);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(DragDropEffects.None, args.DragEffects);
            Assert.False(cnyView.FindControl<Border>("InsertLineTop")!.IsVisible);
            Assert.False(cnyView.FindControl<Border>("InsertLineBottom")!.IsVisible);

            // 松手也落不进目标上方：钳到目标正下方
            cnyRoot.RaiseEvent(DragArgs(DragDrop.DropEvent, cnyRoot, new Point(10, 5), "EUR"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["CNY", "EUR", "USD", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));

            // 目标行下半区是合法位置：高亮目标行下缘
            var argsBelow = DragArgs(DragDrop.DragOverEvent, cnyRoot, new Point(10, cnyRoot.Bounds.Height - 5), "USD");
            cnyRoot.RaiseEvent(argsBelow);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(DragDropEffects.Move, argsBelow.DragEffects);
            Assert.True(cnyView.FindControl<Border>("InsertLineBottom")!.IsVisible);
        }
        finally
        {
            window.Close();
        }
    }
}
