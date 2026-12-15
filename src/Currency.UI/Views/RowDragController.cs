using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Currency.Presentation.ViewModels;

namespace Currency.UI.Views;

/// <summary>
/// 币种行拖拽排序的会话状态与事件接线。
/// DragOver / Drop 挂在列表 ScrollViewer 上统一处理（行内事件会沿路由冒泡上来，e.Source 是命中元素），
/// 源行由手柄的 PointerPressed 经 <see cref="StartDragAsync"/> 发起。
/// </summary>
public sealed class RowDragController
{
    /// <summary>拖拽数据格式：进程内传递被拖行的币种代码。Avalonia 12 里 DataObject 已废弃，用 DataTransfer。</summary>
    public static readonly DataFormat<string> RowFormat = DataFormat.CreateInProcessFormat<string>("currency-row-code");

    private const double EdgeZone = 32;        // 距视口边缘多近开始自动滚动
    private const double AutoScrollStep = 12;  // 每个 tick 滚动的像素

    private readonly ScrollViewer _scrollViewer;
    private readonly MainViewModel _viewModel;
    private readonly DispatcherTimer _autoScroll;
    private CurrencyRowView? _highlighted;
    private Point _pointerInViewport;

    public RowDragController(ScrollViewer scrollViewer, MainViewModel viewModel)
    {
        _scrollViewer = scrollViewer;
        _viewModel = viewModel;
        _autoScroll = new DispatcherTimer(
            TimeSpan.FromMilliseconds(50), DispatcherPriority.Input, (_, _) => AutoScrollTick());

        DragDrop.SetAllowDrop(_scrollViewer, true);
        DragDrop.AddDragOverHandler(_scrollViewer, OnDragOver);
        DragDrop.AddDragLeaveHandler(_scrollViewer, OnDragLeave);
        DragDrop.AddDropHandler(_scrollViewer, OnDrop);
    }

    /// <summary>换绑列表时解绑事件，防止旧控制器继续响应。</summary>
    public void Detach()
    {
        _autoScroll.Stop();
        DragDrop.RemoveDragOverHandler(_scrollViewer, OnDragOver);
        DragDrop.RemoveDragLeaveHandler(_scrollViewer, OnDragLeave);
        DragDrop.RemoveDropHandler(_scrollViewer, OnDrop);
    }

    /// <summary>手柄按下后调用：发起平台拖拽，结束（松手或取消）后清理会话。</summary>
    public async Task StartDragAsync(CurrencyRowView rowView, PointerPressedEventArgs e)
    {
        var row = rowView.ViewModel;
        if (row is null || (_viewModel.IsCompareMode && row.IsCompareTarget)) return;

        var transfer = new DataTransfer();
        transfer.Add(DataTransferItem.Create(RowFormat, row.Currency.Code));
        rowView.Opacity = 0.5;   // 拖拽期间弱化源行
        try
        {
            await DragDrop.DoDragDropAsync(e, transfer, DragDropEffects.Move);
        }
        finally
        {
            rowView.Opacity = 1;
            HideLine();
            _autoScroll.Stop();
        }
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        if (FindDraggedRow(e) is not { } draggedRow)
        {
            e.DragEffects = DragDropEffects.None;
            HideLine();
            return;
        }

        // 记录指针位置供自动滚动定时器用；行到行之间会重复触发，Start 即续期
        _pointerInViewport = e.GetPosition(_scrollViewer);
        _autoScroll.Start();

        var insertionIndex = ComputeInsertionIndex(e, out var targetView);
        var invalid = _viewModel.IsCompareMode && insertionIndex < 1;   // 想放到目标行上方
        var noOp = RowDragMath.ToMoveIndex(_viewModel.Rows.IndexOf(draggedRow), insertionIndex) is null;
        e.DragEffects = invalid ? DragDropEffects.None : DragDropEffects.Move;

        if (invalid || noOp)
        {
            HideLine();
            return;
        }

        ShowLine(targetView, insertionIndex);
    }

    private void OnDragLeave(object? sender, DragEventArgs e)
    {
        HideLine();
        // 行到行之间移动也会冒泡出 DragLeave；指针真出了列表范围才停自动滚动
        var position = e.GetPosition(_scrollViewer);
        if (position.X < 0 || position.Y < 0
            || position.X > _scrollViewer.Viewport.Width || position.Y > _scrollViewer.Viewport.Height)
        {
            _autoScroll.Stop();
        }
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        e.Handled = true;
        HideLine();
        _autoScroll.Stop();
        if (FindDraggedRow(e) is not { } draggedRow) return;
        _viewModel.MoveRowTo(draggedRow, ComputeInsertionIndex(e, out _));
    }

    private CurrencyRowViewModel? FindDraggedRow(DragEventArgs e)
    {
        var code = e.DataTransfer.TryGetValue(RowFormat);
        return code is null ? null : _viewModel.Rows.FirstOrDefault(row => row.Currency.Code == code);
    }

    /// <summary>插入点：目标行上半区 = 该行之前，下半区 = 之后；指针不在任何行上 = 追加到末尾。</summary>
    private int ComputeInsertionIndex(DragEventArgs e, out CurrencyRowView? targetView)
    {
        targetView = (e.Source as Visual)?.GetVisualAncestors().OfType<CurrencyRowView>().FirstOrDefault();
        if (targetView?.ViewModel is not { } target) return _viewModel.Rows.Count;

        return RowDragMath.GetInsertionIndex(
            _viewModel.Rows.IndexOf(target), e.GetPosition(targetView).Y, targetView.Bounds.Height);
    }

    private void ShowLine(CurrencyRowView? targetView, int insertionIndex)
    {
        // 追加到末尾时指针不在行上，高亮最后一行的下缘
        if (targetView is null)
        {
            var lastRow = _scrollViewer.GetVisualDescendants().OfType<CurrencyRowView>().LastOrDefault();
            if (lastRow is null) return;
            ShowLineOn(lastRow, above: false);
            return;
        }

        var targetIndex = targetView.ViewModel is { } target ? _viewModel.Rows.IndexOf(target) : -1;
        ShowLineOn(targetView, above: insertionIndex == targetIndex);
    }

    private void ShowLineOn(CurrencyRowView rowView, bool above)
    {
        if (_highlighted is { } previous && !ReferenceEquals(previous, rowView))
        {
            SetLine(previous, above: null);
        }
        _highlighted = rowView;
        SetLine(rowView, above);
    }

    private void SetLine(CurrencyRowView rowView, bool? above)
    {
        rowView.FindControl<Border>("InsertLineTop")!.IsVisible = above == true;
        rowView.FindControl<Border>("InsertLineBottom")!.IsVisible = above == false;
    }

    private void HideLine()
    {
        if (_highlighted is not { } previous) return;
        SetLine(previous, above: null);
        _highlighted = null;
    }

    private void AutoScrollTick()
    {
        var viewportHeight = _scrollViewer.Viewport.Height;
        var offset = _scrollViewer.Offset;
        if (_pointerInViewport.Y < EdgeZone)
        {
            offset = new Vector(offset.X, Math.Max(0, offset.Y - AutoScrollStep));
        }
        else if (_pointerInViewport.Y > viewportHeight - EdgeZone)
        {
            var maxOffset = _scrollViewer.Extent.Height - viewportHeight;
            offset = new Vector(offset.X, Math.Min(maxOffset, offset.Y + AutoScrollStep));
        }
        else
        {
            return;
        }
        _scrollViewer.Offset = offset;
    }
}
