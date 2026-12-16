using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Currency.Presentation.ViewModels;

namespace Currency.UI.Views;

/// <summary>
/// 币种行指针拖拽排序：手柄按下超过阈值后捕获指针，被拖行 1:1 跟手浮起，
/// 其余行带缓动平移让位；松手缓动落位后提交 MoveRowTo，Esc 或捕获丢失则取消。
/// </summary>
public sealed class RowDragController
{
    private const double DragThreshold = 4;
    private const double EdgeZone = 32;
    private const double MaxScrollStep = 8;

    private readonly ScrollViewer _scrollViewer;
    private readonly MainViewModel _viewModel;
    private readonly DispatcherTimer _autoScroll;

    private Panel? _panel;
    private CurrencyRowView? _pendingRow;
    private Point _pressPoint;

    private CurrencyRowView? _draggedRow;
    private double[] _centersY = [];
    private double[] _otherCentersY = [];
    private double _rowHeight;
    private int _oldIndex;
    private int _minSlot;
    private int _maxSlot;
    private int _slot;
    private Point _pointerInViewport;
    private Point _lastPanelPoint;
    private bool _committing;
    private bool _detached;
    private IPointer? _capturedPointer;
    private TopLevel? _keyHandlerTarget;

    /// <summary>松手/取消动画时长；界面测试置为 0 以同步完成。</summary>
    internal TimeSpan SettleDuration { get; set; } = TimeSpan.FromMilliseconds(180);

    /// <summary>其余行让位过渡时长；界面测试置为 0 以同步完成。</summary>
    internal TimeSpan ShiftDuration { get; set; } = TimeSpan.FromMilliseconds(180);

    public bool IsDragging => _draggedRow is not null;

    public RowDragController(ScrollViewer scrollViewer, MainViewModel viewModel)
    {
        _scrollViewer = scrollViewer;
        _viewModel = viewModel;
        _autoScroll = new DispatcherTimer(
            TimeSpan.FromMilliseconds(16), DispatcherPriority.Input, (_, _) => AutoScrollTick());

        _scrollViewer.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, RoutingStrategies.Bubble, handledEventsToo: true);
        _scrollViewer.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
        _scrollViewer.PointerCaptureLost += OnPointerCaptureLost;
    }

    /// <summary>换绑或销毁时解绑事件并同步清理会话。</summary>
    public void Detach()
    {
        _detached = true;
        _scrollViewer.RemoveHandler(InputElement.PointerMovedEvent, OnPointerMoved);
        _scrollViewer.RemoveHandler(InputElement.PointerReleasedEvent, OnPointerReleased);
        _scrollViewer.PointerCaptureLost -= OnPointerCaptureLost;
        CleanupSession();
    }

    /// <summary>手柄左键按下：仅记录起点，待指针位移超过阈值再进入拖拽。</summary>
    public void BeginPress(CurrencyRowView rowView, PointerPressedEventArgs e)
    {
        if (_detached || _committing || _draggedRow is not null || _pendingRow is not null) return;
        var row = rowView.ViewModel;
        if (row is null || (_viewModel.IsCompareMode && row.IsCompareTarget)) return;
        if (rowView.GetVisualAncestors().OfType<Panel>().FirstOrDefault() is not { } panel) return;

        _panel = panel;
        _pendingRow = rowView;
        _pressPoint = e.GetPosition(panel);
        _capturedPointer = e.Pointer;
        e.Pointer.Capture(_scrollViewer);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_committing) return;

        var point = e.GetPosition(_panel ?? (Control)_scrollViewer);
        if (_draggedRow is null)
        {
            if (_pendingRow is null) return;
            if (!e.GetCurrentPoint(_scrollViewer).Properties.IsLeftButtonPressed)
            {
                // 左键已松开（如释放事件未送达）：清理待拖拽状态，杜绝无按键幽灵拖拽
                _pendingRow = null;
                _panel = null;
                ReleaseCapture();
                return;
            }

            var delta = point - _pressPoint;
            if (Math.Abs(delta.X) < DragThreshold && Math.Abs(delta.Y) < DragThreshold) return;
            BeginDrag(e.Pointer);
            if (_draggedRow is null) return;
            point = e.GetPosition(_panel);
        }

        _pointerInViewport = e.GetPosition(_scrollViewer);
        UpdateDragVisuals(point);
        e.Handled = true;
    }

    private void BeginDrag(IPointer pointer)
    {
        if (_pendingRow is not { } row || _panel is not { } panel) return;
        var views = GetRowViews();
        var index = views.IndexOf(row);
        if (index < 0 || _viewModel.Rows.Count != views.Count)
        {
            _pendingRow = null;
            _panel = null;
            ReleaseCapture();
            return;
        }

        _draggedRow = row;
        _pendingRow = null;
        _oldIndex = index;
        _slot = index;
        _minSlot = _viewModel.IsCompareMode ? 1 : 0;
        _maxSlot = views.Count - 1;
        _rowHeight = row.Bounds.Height;
        _centersY = views.Select(v => v.TranslatePoint(v.Bounds.Center, panel)!.Value.Y).ToArray();
        _otherCentersY = _centersY.Where((_, i) => i != index).ToArray();

        foreach (var view in views)
        {
            var transform = new TranslateTransform();
            if (!ReferenceEquals(view, row))
            {
                transform.Transitions = new Transitions
                {
                    new DoubleTransition
                    {
                        Property = TranslateTransform.YProperty,
                        Duration = ShiftDuration,
                        Easing = new CubicEaseOut()
                    }
                };
            }
            view.RenderTransform = transform;
        }
        row.SetElevated(true);
        _capturedPointer = pointer;
        pointer.Capture(_scrollViewer);

        if (TopLevel.GetTopLevel(_scrollViewer) is { } topLevel)
        {
            topLevel.AddHandler(InputElement.KeyDownEvent, OnTopLevelKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
            _keyHandlerTarget = topLevel;
        }
        _autoScroll.Start();
    }

    private void UpdateDragVisuals(Point pointerInPanel)
    {
        if (_draggedRow is null || _panel is null) return;
        _lastPanelPoint = pointerInPanel;

        var rawDelta = pointerInPanel - _pressPoint;
        var rawCenterY = _centersY[_oldIndex] + rawDelta.Y;
        var dampedCenterY = RowDragMath.ApplyRubberBand(rawCenterY, _centersY[_minSlot], _centersY[_maxSlot]);
        _slot = RowDragMath.GetSlot(dampedCenterY, _otherCentersY, _minSlot, _maxSlot);

        var views = GetRowViews();
        for (var i = 0; i < views.Count; i++)
        {
            if (ReferenceEquals(views[i], _draggedRow)) continue;
            if (views[i].RenderTransform is TranslateTransform siblingTransform)
            {
                siblingTransform.Y = RowDragMath.GetSiblingShift(i, _oldIndex, _slot, _rowHeight);
            }
        }

        if (_draggedRow.RenderTransform is TranslateTransform draggedTransform)
        {
            draggedTransform.X = rawDelta.X;
            draggedTransform.Y = dampedCenterY - _centersY[_oldIndex];
        }
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_pendingRow is not null)
        {
            if (e.GetCurrentPoint(_scrollViewer).Properties.IsLeftButtonPressed) return;
            _pendingRow = null;
            _panel = null;
            ReleaseCapture();
            return;
        }
        if (_draggedRow is null || _committing) return;
        if (e.GetCurrentPoint(_scrollViewer).Properties.IsLeftButtonPressed) return;

        var targetSlot = _slot;   // 固化目标槽位，落位动画与提交均使用该值
        _committing = true;       // 先置位，避免 Capture(null) 同步触发的 PointerCaptureLost 走取消分支
        _autoScroll.Stop();
        ReleaseCapture();
        _ = FinishDropAsync(targetSlot);
    }

    private async Task FinishDropAsync(int targetSlot)
    {
        var dragged = _draggedRow!;
        var targetY = RowDragMath.GetDraggedRestingOffset(_oldIndex, targetSlot, _rowHeight);
        try
        {
            if (SettleDuration > TimeSpan.Zero)
            {
                await AnimateDraggedToAsync(dragged, targetY, SettleDuration);
            }

            if (dragged.ViewModel is { } row && _viewModel.Rows.Count == _centersY.Length)
            {
                _viewModel.MoveRowTo(row, RowDragMath.ToInsertionIndex(_oldIndex, targetSlot));
            }
        }
        finally
        {
            CleanupSession();
            _committing = false;
        }
    }

    private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _capturedPointer = null;
        if (_committing) return;
        if (_draggedRow is not null)
        {
            _ = CancelDragAsync();
        }
        else if (_pendingRow is not null)
        {
            // 阈值前捕获被外部抢占或释放：清理待拖拽状态，不误走拖拽取消
            _pendingRow = null;
            _panel = null;
        }
    }

    private void ReleaseCapture()
    {
        if (ReferenceEquals(_capturedPointer?.Captured, _scrollViewer))
        {
            _capturedPointer.Capture(null);
        }
        _capturedPointer = null;
    }

    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || _draggedRow is null || _committing) return;
        e.Handled = true;
        _ = CancelDragAsync();
    }

    private async Task CancelDragAsync()
    {
        if (_committing) return;

        if (_draggedRow is not { } dragged)
        {
            _pendingRow = null;
            _panel = null;
            ReleaseCapture();
            return;
        }

        _committing = true;
        _autoScroll.Stop();
        ReleaseCapture();

        foreach (var view in GetRowViews())
        {
            if (!ReferenceEquals(view, dragged) && view.RenderTransform is TranslateTransform siblingTransform)
            {
                siblingTransform.Y = 0;
            }
        }

        try
        {
            if (SettleDuration > TimeSpan.Zero)
            {
                await AnimateDraggedToAsync(dragged, 0, SettleDuration);
            }
        }
        finally
        {
            CleanupSession();
            _committing = false;
        }
    }

    private async Task AnimateDraggedToAsync(CurrencyRowView dragged, double targetY, TimeSpan duration)
    {
        if (dragged.RenderTransform is not TranslateTransform transform) return;
        var animation = new Animation
        {
            Duration = duration,
            Easing = new CubicEaseOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters =
                    {
                        new Setter(TranslateTransform.XProperty, transform.X),
                        new Setter(TranslateTransform.YProperty, transform.Y),
                    }
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters =
                    {
                        new Setter(TranslateTransform.XProperty, 0.0),
                        new Setter(TranslateTransform.YProperty, targetY),
                    }
                }
            }
        };
        await animation.RunAsync(dragged);
    }

    private void AutoScrollTick()
    {
        if (_draggedRow is null || _panel is null) return;
        var viewportHeight = _scrollViewer.Viewport.Height;
        var maxOffset = Math.Max(0, _scrollViewer.Extent.Height - viewportHeight);
        var currentY = _scrollViewer.Offset.Y;
        var delta = RowDragMath.GetAutoScrollDelta(_pointerInViewport.Y, viewportHeight, EdgeZone, MaxScrollStep);
        if (Math.Abs(delta) < 0.01) return;

        var newY = Math.Clamp(currentY + delta, 0, maxOffset);
        if (Math.Abs(newY - currentY) < 0.01) return;
        _scrollViewer.Offset = new Vector(_scrollViewer.Offset.X, newY);
        // 内容滚动后，同一视口指针在 Panel 坐标系中同步平移，保持跟手并刷新槽位
        UpdateDragVisuals(_lastPanelPoint + new Point(0, newY - currentY));
    }

    private List<CurrencyRowView> GetRowViews() =>
        _scrollViewer.GetVisualDescendants().OfType<CurrencyRowView>().ToList();

    private void CleanupSession()
    {
        _autoScroll.Stop();
        ReleaseCapture();
        if (_keyHandlerTarget is { } keyHandlerTarget)
        {
            keyHandlerTarget.RemoveHandler(InputElement.KeyDownEvent, OnTopLevelKeyDown);
            _keyHandlerTarget = null;
        }

        foreach (var view in GetRowViews())
        {
            view.RenderTransform = null;
            view.SetElevated(false);
        }
        _draggedRow?.SetElevated(false);
        _pendingRow = null;
        _draggedRow = null;
        _panel = null;
        _centersY = [];
        _otherCentersY = [];
    }
}
