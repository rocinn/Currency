using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Currency.Presentation.ViewModels;
using Currency.UI.Views;
using Ursa.Controls;

namespace Currency.UI.Views;

public partial class MainView : UserControl
{
    private readonly List<KeyBinding> _shortcuts = [];

    private MainViewModel? _viewModel;

    public MainView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    /// <summary>行拖拽会话控制器。拿到 DataContext 后创建一次。</summary>
    public RowDragController? RowDrag { get; private set; }

    private void TryCreateDragController()
    {
        if (_viewModel is null || RowDrag is not null) return;
        if (this.FindControl<ScrollViewer>("RowsScrollViewer") is not { } scrollViewer) return;
        RowDrag = new RowDragController(scrollViewer, _viewModel);
    }

    // Toast 管理器需要 TopLevel，所以等视图进入可视化树之后再创建
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (_viewModel is { Notifications: null } && TopLevel.GetTopLevel(this) is { } topLevel)
        {
            _viewModel.Notifications = new ToastAdapter(new WindowToastManager(topLevel) { MaxItems = 3 });
        }

        RegisterShortcuts();
        TryCreateDragController();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        RowDrag?.Detach();
        if (TopLevel.GetTopLevel(this) is { } topLevel)
        {
            foreach (var binding in _shortcuts) topLevel.KeyBindings.Remove(binding);
        }
        _shortcuts.Clear();
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel is not null) _viewModel.AddCurrencyRequested -= OnAddCurrencyRequested;
        _viewModel = DataContext as MainViewModel;
        if (_viewModel is null) return;

        _viewModel.AddCurrencyRequested += OnAddCurrencyRequested;
        RegisterShortcuts();
        TryCreateDragController();
    }

    // Avalonia 12 里 KeyBindings 变成只读列表，XAML 不能再声明，只能在代码里加。
    // 快捷键必须挂在 TopLevel 上：Avalonia 沿视觉父级链查找，没有焦点时从窗口开始查，
    // 挂在视图自己身上会完全不生效。
    private void RegisterShortcuts()
    {
        if (_viewModel is null || TopLevel.GetTopLevel(this) is not { } topLevel) return;

        foreach (var binding in _shortcuts) topLevel.KeyBindings.Remove(binding);
        _shortcuts.Clear();

        _shortcuts.Add(AddShortcut(topLevel, new KeyGesture(Key.F, KeyModifiers.Control), _viewModel.OpenAddDialogCommand));
        _shortcuts.Add(AddShortcut(topLevel, new KeyGesture(Key.F5), _viewModel.RefreshCommand));
        _shortcuts.Add(AddShortcut(topLevel, new KeyGesture(Key.R, KeyModifiers.Control), _viewModel.RefreshCommand));
    }

    private static KeyBinding AddShortcut(TopLevel topLevel, KeyGesture gesture, System.Windows.Input.ICommand command)
    {
        var binding = new KeyBinding { Gesture = gesture, Command = command };
        topLevel.KeyBindings.Add(binding);
        return binding;
    }

    private void OnAddCurrencyRequested(object? sender, EventArgs e)
    {
        if (_viewModel is null) return;
        OverlayDialog.ShowCustom<AddCurrencyView, AddCurrencyViewModel>(
            _viewModel.CreateAddCurrencyViewModel(),
            options: new OverlayDialogOptions { CanLightDismiss = true });
    }

    private async void OnSourceLinkClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel?.SourceUri is { } uri && TopLevel.GetTopLevel(this) is { } topLevel)
        {
            await topLevel.Launcher.LaunchUriAsync(uri);
        }
    }
}
