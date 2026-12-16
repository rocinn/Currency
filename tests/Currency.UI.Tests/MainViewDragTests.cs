using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Currency.Core.Logging;
using Currency.Presentation;
using Currency.Presentation.Localization;
using Currency.Presentation.ViewModels;
using Currency.UI.Views;

namespace Currency.UI.Tests;

/// <summary>拖拽槽位、让位与阻尼换算纯函数，不依赖界面。</summary>
public class RowDragMathTests
{
    // 四行中心 Y：36, 108, 180, 252（行高 72）
    private static readonly double[] OtherCentersWhenDraggingLast = [36, 108, 180];

    [Theory]
    [InlineData(20, 0)]     // 第一行中线上方 → 槽位 0
    [InlineData(90, 1)]     // 越过第一行中线 → 槽位 1
    [InlineData(150, 2)]    // 越过第二行中线 → 槽位 2
    [InlineData(300, 3)]    // 越过末行中线 → 槽位 3
    public void Get_Slot_Counts_Crossed_Row_Centers(double centerY, int expected) =>
        Assert.Equal(expected, RowDragMath.GetSlot(centerY, OtherCentersWhenDraggingLast, 0, 3));

    [Fact]
    public void Get_Slot_Clamps_To_Min_Slot() =>
        Assert.Equal(1, RowDragMath.GetSlot(10, OtherCentersWhenDraggingLast, 1, 3));

    [Theory]
    [InlineData(3, 1, 0, 0)]     // 拖末行到 1：索引 0（槽位上方）不动
    [InlineData(3, 1, 1, 72)]    // 拖末行到 1：索引 1 向下让位
    [InlineData(3, 1, 2, 72)]    // 拖末行到 1：索引 2 向下让位
    [InlineData(3, 1, 3, 0)]     // 被拖行自身不由本函数处理
    [InlineData(0, 2, 1, -72)]   // 拖首行到 2：第 2 行向上让位
    [InlineData(0, 2, 3, 0)]     // 拖首行到 2：第 4 行不动
    [InlineData(2, 2, 0, 0)]     // 原地放回：全部不动
    public void Get_Sibling_Shift_Makes_Room(int oldIndex, int slot, int rowIndex, double expected) =>
        Assert.Equal(expected, RowDragMath.GetSiblingShift(rowIndex, oldIndex, slot, 72));

    [Theory]
    [InlineData(3, 1, -144)]
    [InlineData(1, 3, 144)]
    [InlineData(2, 2, 0)]
    public void Get_Dragged_Resting_Offset_Targets_Slot(int oldIndex, int slot, double expected) =>
        Assert.Equal(expected, RowDragMath.GetDraggedRestingOffset(oldIndex, slot, 72));

    [Theory]
    [InlineData(3, 1, 1)]
    [InlineData(1, 3, 4)]
    [InlineData(1, 0, 0)]
    [InlineData(2, 2, 3)]
    public void To_Insertion_Index_Maps_Slot_For_MoveRowTo(int oldIndex, int slot, int expected) =>
        Assert.Equal(expected, RowDragMath.ToInsertionIndex(oldIndex, slot));

    [Fact]
    public void Apply_Rubber_Band_Damps_Only_Out_Of_Bounds()
    {
        Assert.Equal(100, RowDragMath.ApplyRubberBand(100, 36, 252));
        Assert.Equal(36 - 100 * 0.35, RowDragMath.ApplyRubberBand(-64, 36, 252), 6);
        Assert.Equal(252 + 48 * 0.35, RowDragMath.ApplyRubberBand(300, 36, 252), 6);
    }

    [Theory]
    [InlineData(100, 200, 0)]      // 中间区域不滚动
    [InlineData(32, 200, 0)]       // 上边缘边界不滚动
    [InlineData(0, 200, -8)]       // 顶到上边缘：全速向上
    [InlineData(16, 200, -4)]      // 距上边缘一半：半速向上
    [InlineData(168, 200, 0)]      // 下边缘边界不滚动
    [InlineData(184, 200, 4)]      // 距下边缘一半：半速向下
    [InlineData(200, 200, 8)]      // 顶到下边缘：全速向下
    [InlineData(-10, 200, -8)]     // 指针移出视口上方：钳制全速
    public void Get_Auto_Scroll_Delta_Scales_With_Edge_Proximity(double pointerY, double viewportHeight, double expected) =>
        Assert.Equal(expected, RowDragMath.GetAutoScrollDelta(pointerY, viewportHeight), 6);
}

/// <summary>手柄可见性与真实指针/键盘拖拽排序的界面测试。</summary>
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

    [AvaloniaFact]
    public async Task Grip_Is_Visible_On_Every_Row_In_Both_Modes()
    {
        var (viewModel, window) = await CreateAsync();
        try
        {
            Assert.All(window.GetVisualDescendants().OfType<CurrencyRowView>(),
                view => Assert.True(view.FindControl<Border>("DragHandle")!.IsVisible));

            viewModel.SetCompareMode(true);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));
            Assert.All(window.GetVisualDescendants().OfType<CurrencyRowView>(),
                view => Assert.True(view.FindControl<Border>("DragHandle")!.IsVisible));

            viewModel.SetCompareMode(false);
            Dispatcher.UIThread.RunJobs();
            Assert.All(window.GetVisualDescendants().OfType<CurrencyRowView>(),
                view => Assert.True(view.FindControl<Border>("DragHandle")!.IsVisible));
        }
        finally
        {
            window.Close();
        }
    }

    private static async Task<(MainViewModel ViewModel, MainView View, Window Window)> CreateDragAsync()
    {
        var (viewModel, window) = await CreateAsync();
        var view = Assert.IsType<MainView>(window.Content);
        view.RowDrag!.SettleDuration = TimeSpan.Zero;
        view.RowDrag.ShiftDuration = TimeSpan.Zero;
        return (viewModel, view, window);
    }

    private static Point InWindow(Control control, Window window) =>
        control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    private static double? ShiftY(Window window, string code) =>
        (RowView(window, code).RenderTransform as TranslateTransform)?.Y;

    private static double? TargetShiftY(Window window, string code) =>
        (RowView(window, code).RenderTransform as TranslateTransform) is { } transform
            ? transform.GetBaseValue(TranslateTransform.YProperty).GetValueOrDefault()
            : null;

    /// <summary>在有界超时内泵送渲染与调度循环，等待基于真实单调时钟的 DispatcherTimer 触发。</summary>
    private static async Task PumpUntilAsync(Func<bool> condition, string description, int timeoutMs = 2000)
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        while (!condition())
        {
            Assert.True(Environment.TickCount64 < deadline, $"Timed out waiting for {description}.");
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(1);
            Dispatcher.UIThread.RunJobs();
            await Task.Delay(5);
        }
    }

    [AvaloniaFact]
    public async Task Drag_Below_Threshold_Does_Not_Start_Drag()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            var grip = RowView(window, "USD").FindControl<Border>("DragHandle")!;
            var start = InWindow(grip, window);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(start + new Point(0, 2), RawInputModifiers.LeftMouseButton);
            window.MouseUp(start + new Point(0, 2), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.False(view.RowDrag!.IsDragging);
            Assert.Null(RowView(window, "USD").RenderTransform);
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Drag_Upward_Shifts_Siblings_And_Commits_On_Release()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            var eurView = RowView(window, "EUR");
            var grip = eurView.FindControl<Border>("DragHandle")!;
            var start = InWindow(grip, window);
            var usdView = RowView(window, "USD");

            window.MouseDown(start, MouseButton.Left);
            // 超过 4px 阈值：进入拖拽，源行浮起
            window.MouseMove(start + new Point(0, -10), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.RowDrag!.IsDragging);
            Assert.Equal(10, eurView.ZIndex);

            // 拖 EUR 中心越过 USD 中心：USD 与 JPY 向下让出一个行高
            var usdCenter = InWindow(usdView, window);
            window.MouseMove(start + new Point(0, usdCenter.Y - 20 - start.Y), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            var height = usdView.Bounds.Height;
            Assert.Equal(height, ShiftY(window, "USD"));
            Assert.Equal(height, ShiftY(window, "JPY"));
            Assert.Equal(0, ShiftY(window, "CNY"));
            // 拖动中尚未提交数据
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));

            // 松手落位：EUR 排到索引 1，所有视觉状态复位
            window.MouseUp(start + new Point(0, usdCenter.Y - 20 - start.Y), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.False(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "EUR", "USD", "JPY"], viewModel.Rows.Select(r => r.Currency.Code));
            Assert.All(new[] { "CNY", "EUR", "USD", "JPY" }, code =>
            {
                Assert.Null(RowView(window, code).RenderTransform);
                Assert.Equal(0, RowView(window, code).ZIndex);
            });
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Drag_Downward_To_End_Appends_And_Drop_On_Own_Slot_Is_NoOp()
    {
        var (viewModel, _, window) = await CreateDragAsync();
        try
        {
            var usdView = RowView(window, "USD");
            var start = InWindow(usdView.FindControl<Border>("DragHandle")!, window);
            var eurCenter = InWindow(RowView(window, "EUR"), window);

            // USD 拖到 EUR 中点下方 → 追加到末尾
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(eurCenter + new Point(0, 10), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(-usdView.Bounds.Height, ShiftY(window, "JPY"));
            Assert.Equal(-usdView.Bounds.Height, ShiftY(window, "EUR"));
            window.MouseUp(eurCenter + new Point(0, 10), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["CNY", "JPY", "EUR", "USD"], viewModel.Rows.Select(r => r.Currency.Code));

            // 把 USD 拖回自身槽位松手 → 顺序不变
            var usdStart = InWindow(RowView(window, "USD").FindControl<Border>("DragHandle")!, window);
            window.MouseDown(usdStart, MouseButton.Left);
            window.MouseMove(usdStart + new Point(0, 8), RawInputModifiers.LeftMouseButton);
            window.MouseUp(usdStart + new Point(0, 8), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["CNY", "JPY", "EUR", "USD"], viewModel.Rows.Select(r => r.Currency.Code));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Compare_Mode_Drags_Row_Above_Target_And_Drags_Target_Row()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            viewModel.SetCompareMode(true);
            Dispatcher.UIThread.RunJobs();

            // 1. 普通行 EUR 拖到目标行 CNY 上方
            var eurView = RowView(window, "EUR");
            var start = InWindow(eurView.FindControl<Border>("DragHandle")!, window);
            var cnyCenter = InWindow(RowView(window, "CNY"), window);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(cnyCenter + new Point(0, -40), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(RowView(window, "CNY").Bounds.Height, ShiftY(window, "CNY"));
            Assert.Equal(RowView(window, "CNY").Bounds.Height, ShiftY(window, "USD"));
            Assert.Equal(RowView(window, "CNY").Bounds.Height, ShiftY(window, "JPY"));

            window.MouseUp(cnyCenter + new Point(0, -40), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(["EUR", "CNY", "USD", "JPY"], viewModel.Rows.Select(r => r.Currency.Code));

            // 2. 目标行 CNY 自身拖到 USD 下方，且移动后仍是目标币种
            var targetGrip = RowView(window, "CNY").FindControl<Border>("DragHandle")!;
            var targetStart = InWindow(targetGrip, window);
            var usdCenter = InWindow(RowView(window, "USD"), window);

            window.MouseDown(targetStart, MouseButton.Left);
            window.MouseMove(usdCenter + new Point(0, 10), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.RowDrag!.IsDragging);

            window.MouseUp(usdCenter + new Point(0, 10), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.False(view.RowDrag.IsDragging);
            Assert.Equal(["EUR", "USD", "CNY", "JPY"], viewModel.Rows.Select(r => r.Currency.Code));
            Assert.Equal("CNY", viewModel.CompareTargetCode);
            Assert.True(viewModel.Rows[2].IsCompareTarget);
            Assert.False(viewModel.Rows[2].ShowAmountInput);
            Assert.All(viewModel.Rows.Select(r => r.Currency.Code), code =>
            {
                Assert.Null(RowView(window, code).RenderTransform);
                Assert.Equal(0, RowView(window, code).ZIndex);
            });
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Escape_Cancels_Drag_Without_Reordering()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            var usdView = RowView(window, "USD");
            var start = InWindow(usdView.FindControl<Border>("DragHandle")!, window);
            var eurCenter = InWindow(RowView(window, "EUR"), window);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(eurCenter + new Point(0, 10), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.RowDrag!.IsDragging);

            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            window.MouseUp(eurCenter + new Point(0, 10), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.False(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));
            Assert.Null(RowView(window, "USD").RenderTransform);
            Assert.Equal(0, RowView(window, "USD").ZIndex);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Release_Outside_List_Below_Threshold_Does_Not_Trigger_Ghost_Drag_And_Allows_Next_Drag()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            var usdGrip = RowView(window, "USD").FindControl<Border>("DragHandle")!;
            var usdStart = InWindow(usdGrip, window);

            // 未超 4px 阈值时，直接在列表外（顶部工具栏区域）松手
            window.MouseDown(usdStart, MouseButton.Left);
            window.MouseMove(usdStart + new Point(0, 2), RawInputModifiers.LeftMouseButton);
            window.MouseUp(new Point(12, 12), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            // 无按键重新进入列表移动：不得触发无按键幽灵拖拽
            window.MouseMove(usdStart + new Point(0, -40), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.False(view.RowDrag!.IsDragging);
            Assert.Null(RowView(window, "USD").RenderTransform);
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));

            // 后续可正常拖拽其他行
            var jpyStart = InWindow(RowView(window, "JPY").FindControl<Border>("DragHandle")!, window);
            var eurCenter = InWindow(RowView(window, "EUR"), window);
            window.MouseDown(jpyStart, MouseButton.Left);
            window.MouseMove(eurCenter + new Point(0, 10), RawInputModifiers.LeftMouseButton);
            window.MouseUp(eurCenter + new Point(0, 10), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.False(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "USD", "EUR", "JPY"], viewModel.Rows.Select(r => r.Currency.Code));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Move_Without_Left_Button_After_Press_Does_Not_Start_Drag()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            var start = InWindow(RowView(window, "USD").FindControl<Border>("DragHandle")!, window);

            window.MouseDown(start, MouseButton.Left);
            // 模拟左键释放事件未送达：无左键修饰键的移动不得起手
            window.MouseMove(start + new Point(0, 24), RawInputModifiers.None);
            window.MouseMove(start + new Point(0, 48), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.False(view.RowDrag!.IsDragging);
            Assert.Null(RowView(window, "USD").RenderTransform);

            window.MouseUp(start + new Point(0, 48), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            // 后续正常拖拽不受影响
            var eurStart = InWindow(RowView(window, "EUR").FindControl<Border>("DragHandle")!, window);
            var usdCenter = InWindow(RowView(window, "USD"), window);
            window.MouseDown(eurStart, MouseButton.Left);
            window.MouseMove(usdCenter + new Point(0, -20), RawInputModifiers.LeftMouseButton);
            window.MouseUp(usdCenter + new Point(0, -20), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(["CNY", "EUR", "USD", "JPY"], viewModel.Rows.Select(r => r.Currency.Code));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Pointer_Move_During_Drop_Settle_Does_Not_Change_Target_Slot()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            view.RowDrag!.SettleDuration = TimeSpan.FromMilliseconds(200);

            var start = InWindow(RowView(window, "EUR").FindControl<Border>("DragHandle")!, window);
            var usdCenter = InWindow(RowView(window, "USD"), window);
            var cnyCenter = InWindow(RowView(window, "CNY"), window);
            var dropPoint = start + new Point(0, usdCenter.Y - 20 - start.Y);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(dropPoint, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.RowDrag.IsDragging);
            Assert.Equal(0, ShiftY(window, "CNY"));
            Assert.Equal(72, ShiftY(window, "USD"));
            Assert.Equal(72, ShiftY(window, "JPY"));

            // 松手开始落位动画（动画未结束时尚未提交数据）
            window.MouseUp(dropPoint, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));

            // 动画进行中悬停到 CNY 上方：不得篡改槽位或让其他行重新让位
            window.MouseMove(cnyCenter + new Point(0, -10), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, ShiftY(window, "CNY"));
            Assert.Equal(72, ShiftY(window, "USD"));
            Assert.Equal(72, ShiftY(window, "JPY"));

            await Task.Delay(300);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(5);
            Dispatcher.UIThread.RunJobs();

            Assert.False(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "EUR", "USD", "JPY"], viewModel.Rows.Select(r => r.Currency.Code));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Pointer_Move_During_Escape_Cancel_Does_Not_ReShift_Or_Reorder()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            view.RowDrag!.SettleDuration = TimeSpan.FromMilliseconds(200);

            var start = InWindow(RowView(window, "USD").FindControl<Border>("DragHandle")!, window);
            var eurCenter = InWindow(RowView(window, "EUR"), window);
            var cnyCenter = InWindow(RowView(window, "CNY"), window);
            var dragPoint = eurCenter + new Point(0, 10);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(dragPoint, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(-72, ShiftY(window, "JPY"));
            Assert.Equal(-72, ShiftY(window, "EUR"));

            // Esc 开始取消归位动画：兄弟行同步归零
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.RowDrag!.IsDragging);
            Assert.Equal(0, ShiftY(window, "JPY"));
            Assert.Equal(0, ShiftY(window, "EUR"));

            // 动画进行中悬停移动：不得重新让位
            window.MouseMove(cnyCenter + new Point(0, -10), RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, ShiftY(window, "JPY"));
            Assert.Equal(0, ShiftY(window, "EUR"));

            await Task.Delay(300);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(5);
            Dispatcher.UIThread.RunJobs();

            Assert.False(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));
            Assert.All(new[] { "CNY", "USD", "JPY", "EUR" }, code =>
            {
                Assert.Null(RowView(window, code).RenderTransform);
                Assert.Equal(0, RowView(window, code).ZIndex);
            });
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Escape_Cancel_Resets_Sibling_Target_Shifts_Immediately()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            view.RowDrag!.ShiftDuration = TimeSpan.FromMilliseconds(100);
            view.RowDrag.SettleDuration = TimeSpan.FromMilliseconds(200);

            var start = InWindow(RowView(window, "USD").FindControl<Border>("DragHandle")!, window);
            var eurCenter = InWindow(RowView(window, "EUR"), window);
            var dragPoint = eurCenter + new Point(0, 10);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(dragPoint, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.RowDrag.IsDragging);
            Assert.Equal(-72, TargetShiftY(window, "JPY"));
            Assert.Equal(-72, TargetShiftY(window, "EUR"));

            // Esc 开始取消：兄弟行目标位移立即归零，由各自 DoubleTransition 与被拖行同步缓动归位
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.True(view.RowDrag.IsDragging);
            Assert.Equal(0, TargetShiftY(window, "JPY"));
            Assert.Equal(0, TargetShiftY(window, "EUR"));

            await Task.Delay(300);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(5);
            Dispatcher.UIThread.RunJobs();

            Assert.False(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));
            Assert.All(new[] { "CNY", "USD", "JPY", "EUR" }, code =>
            {
                Assert.Null(RowView(window, code).RenderTransform);
                Assert.Equal(0, RowView(window, code).ZIndex);
            });
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Releasing_Right_Button_While_Left_Held_Does_Not_Commit_Drag()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            var start = InWindow(RowView(window, "USD").FindControl<Border>("DragHandle")!, window);
            var eurCenter = InWindow(RowView(window, "EUR"), window);
            var dragPoint = eurCenter + new Point(0, 10);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(dragPoint, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.RowDrag!.IsDragging);

            // 左键仍按住时松开右键：不得提前提交落位
            window.MouseDown(dragPoint, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            window.MouseUp(dragPoint, MouseButton.Right, RawInputModifiers.LeftMouseButton);
            // Avalonia MouseDevice 会将仍按住左键的右键松开转为 PointerMoved；
            // 直接向捕获指针的 ScrollViewer 派发右键 PointerReleased，覆盖控制器对左键是否仍按下的守卫
            var scrollViewer = Assert.IsType<ScrollViewer>(view.FindControl<ScrollViewer>("RowsScrollViewer"));
            scrollViewer.RaiseEvent(new PointerReleasedEventArgs(
                scrollViewer,
                new Pointer(1, PointerType.Mouse, true),
                window,
                dragPoint,
                0,
                new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.RightButtonReleased),
                KeyModifiers.None,
                MouseButton.Right));
            Dispatcher.UIThread.RunJobs();

            Assert.True(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));

            // 左键松开才真正落位提交
            window.MouseUp(dragPoint, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.False(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "JPY", "EUR", "USD"], viewModel.Rows.Select(r => r.Currency.Code));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Detach_During_Drag_Cleans_Up_Synchronously_And_Ignores_Escape()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            view.RowDrag!.ShiftDuration = TimeSpan.FromMilliseconds(100);
            view.RowDrag.SettleDuration = TimeSpan.FromMilliseconds(200);

            var scrollViewer = Assert.IsType<ScrollViewer>(view.FindControl<ScrollViewer>("RowsScrollViewer"));
            var start = InWindow(RowView(window, "USD").FindControl<Border>("DragHandle")!, window);
            var eurCenter = InWindow(RowView(window, "EUR"), window);
            var dragPoint = eurCenter + new Point(0, 10);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(dragPoint, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.RowDrag.IsDragging);
            Assert.Equal(-72, TargetShiftY(window, "JPY"));
            Assert.Equal(-72, TargetShiftY(window, "EUR"));

            // 分离控制器：同步停止会话（不等待异步动画），并从 TopLevel 摘除 Esc 钩子
            view.RowDrag.Detach();
            Dispatcher.UIThread.RunJobs();

            Assert.False(view.RowDrag.IsDragging);
            foreach (var row in view.GetVisualDescendants().OfType<CurrencyRowView>())
            {
                Assert.Null(row.RenderTransform);
                Assert.Equal(0, row.ZIndex);
            }

            var unhandledEscape = 0;
            window.AddHandler(InputElement.KeyDownEvent, (_, e) =>
            {
                if (e.Key == Key.Escape) unhandledEscape++;
            });
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, unhandledEscape);
            Assert.False(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));

            // 分离后再次按手柄：BeginPress 直接返回，不再捕获指针
            IPointer? pressedPointer = null;
            window.AddHandler(InputElement.PointerPressedEvent, (_, e) => pressedPointer = e.Pointer, handledEventsToo: true);
            window.MouseDown(start, MouseButton.Left);
            window.MouseUp(start, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.NotNull(pressedPointer);
            Assert.NotSame(scrollViewer, pressedPointer.Captured);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Detach_During_Drop_Settle_Cleans_Up_Without_Committing()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            view.RowDrag!.SettleDuration = TimeSpan.FromMilliseconds(200);

            var start = InWindow(RowView(window, "USD").FindControl<Border>("DragHandle")!, window);
            var eurCenter = InWindow(RowView(window, "EUR"), window);
            var dragPoint = eurCenter + new Point(0, 10);

            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(dragPoint, RawInputModifiers.LeftMouseButton);
            window.MouseUp(dragPoint, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));

            // 落位动画进行中把 MainView 移出视觉树：OnDetachedFromVisualTree 触发 Detach，
            // 立即清理会话，不与 _committing 冲突，也不在分离后提交排序
            window.Content = null;
            Dispatcher.UIThread.RunJobs();
            Assert.False(view.RowDrag.IsDragging);

            await Task.Delay(300);
            AvaloniaHeadlessPlatform.ForceRenderTimerTick(5);
            Dispatcher.UIThread.RunJobs();

            Assert.False(view.RowDrag.IsDragging);
            Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(r => r.Currency.Code));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task SetElevated_Toggles_Shadow_Background_And_ZIndex()
    {
        var (_, window) = await CreateAsync();
        try
        {
            var view = RowView(window, "USD");
            var card = view.FindControl<Border>("CardBorder")!;

            Assert.Equal(0, view.ZIndex);
            Assert.Equal(Brushes.Transparent, card.Background);
            Assert.Equal(0, card.BoxShadow.Count);

            view.SetElevated(true);
            Assert.Equal(10, view.ZIndex);
            Assert.NotEqual(Brushes.Transparent, card.Background);
            Assert.True(card.BoxShadow.Count > 0 && card.BoxShadow[0].Blur > 0);

            view.SetElevated(false);
            Assert.Equal(0, view.ZIndex);
            Assert.Equal(Brushes.Transparent, card.Background);
            Assert.Equal(0, card.BoxShadow.Count);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Pointer_Near_Bottom_Edge_AutoScrolls_And_Stays_Clamped()
    {
        var (viewModel, view, window) = await CreateDragAsync();
        try
        {
            window.Height = 320;   // 压缩视口高度，让 4 行（约 288px）超出可视区
            Dispatcher.UIThread.RunJobs();

            var scrollViewer = Assert.IsType<ScrollViewer>(view.FindControl<ScrollViewer>("RowsScrollViewer"));
            var maxOffset = scrollViewer.Extent.Height - scrollViewer.Viewport.Height;
            Assert.True(maxOffset > 0);

            var usdView = RowView(window, "USD");
            var start = InWindow(usdView.FindControl<Border>("DragHandle")!, window);
            var viewportBottom = scrollViewer.TranslatePoint(
                new Point(10, scrollViewer.Viewport.Height - 2), window)!.Value;

            var initialOffsetY = scrollViewer.Offset.Y;
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(viewportBottom, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.RowDrag!.IsDragging);

            // 自动滚动的 DispatcherTimer（16ms）由真实单调时钟驱动，而非 ForceRenderTimerTick 的渲染帧计数；
            // 在有界超时内按条件泵送循环，避免依赖冷启动 JIT 耗时的偶发通过或固定 sleep 的 flaky 等待
            await PumpUntilAsync(() => scrollViewer.Offset.Y > initialOffsetY, "auto-scroll to leave top edge");

            Assert.True(scrollViewer.Offset.Y > initialOffsetY);
            Assert.True(scrollViewer.Offset.Y <= maxOffset);

            // 继续泵送越过可滚动距离，验证自动滚动到底后始终钳制在 maxOffset
            await PumpUntilAsync(() => Math.Abs(scrollViewer.Offset.Y - maxOffset) < 0.001, "auto-scroll to clamp at bottom edge");
            Assert.Equal(maxOffset, scrollViewer.Offset.Y, 6);

            window.MouseUp(viewportBottom, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.False(view.RowDrag.IsDragging);
            Assert.Equal(4, viewModel.Rows.Count);
            Assert.Equal(["CNY", "JPY", "EUR", "USD"], viewModel.Rows.Select(r => r.Currency.Code));
            Assert.Null(RowView(window, "USD").RenderTransform);
            Assert.Equal(0, RowView(window, "USD").ZIndex);
        }
        finally
        {
            window.Close();
        }
    }
}
