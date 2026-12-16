using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Currency.Presentation.ViewModels;

namespace Currency.UI.Views;

public partial class CurrencyRowView : UserControl
{
    public CurrencyRowView()
    {
        InitializeComponent();
    }

    public CurrencyRowViewModel? ViewModel => DataContext as CurrencyRowViewModel;

    /// <summary>切换拖拽浮起外观：置顶、不透明背景（继承基准/最省底色，否则取窗口底色）与柔和投影。</summary>
    public void SetElevated(bool elevated)
    {
        if (elevated)
        {
            var fallbackBackground = TopLevel.GetTopLevel(this)?.Background;
            if (fallbackBackground is null || fallbackBackground == Brushes.Transparent)
            {
                fallbackBackground = Brushes.White;
            }

            CardBorder.Background = RowRoot.Background ?? fallbackBackground;
            CardBorder.BoxShadow = BoxShadows.Parse("0 8 20 0 #2E000000");
            ZIndex = 10;
        }
        else
        {
            CardBorder.Background = Brushes.Transparent;
            CardBorder.BoxShadow = BoxShadows.Parse("0 0 0 0 #00000000");
            ZIndex = 0;
        }
    }

    // 手柄按下记录拖拽起点；会话状态在所属 MainView 的控制器里
    private void OnGripPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border handle || ViewModel is null) return;
        if (!e.GetCurrentPoint(handle).Properties.IsLeftButtonPressed) return;
        e.Handled = true;

        var owner = this.GetVisualAncestors().OfType<MainView>().FirstOrDefault();
        owner?.RowDrag?.BeginPress(this, e);
    }

    private void OnAmountBoxGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (sender is not TextBox box) return;
        ViewModel?.BeginEdit();
        box.SelectAll();   // 聚焦时全选，直接输入即可替换
    }

    private void OnAmountBoxLostFocus(object? sender, RoutedEventArgs e) => ViewModel?.EndEdit();
}
