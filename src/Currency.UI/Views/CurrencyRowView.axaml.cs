using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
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

    // 手柄按下发起拖拽；会话状态在所属 MainView 的控制器里
    private async void OnGripPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border handle || ViewModel is null) return;
        if (!e.GetCurrentPoint(handle).Properties.IsLeftButtonPressed) return;
        e.Handled = true;

        var owner = this.GetVisualAncestors().OfType<MainView>().FirstOrDefault();
        if (owner?.RowDrag is null) return;
        await owner.RowDrag.StartDragAsync(this, e);
    }

    private void OnAmountBoxGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (sender is not TextBox box) return;
        ViewModel?.BeginEdit();
        box.SelectAll();   // 聚焦时全选，直接输入即可替换
    }

    private void OnAmountBoxLostFocus(object? sender, RoutedEventArgs e) => ViewModel?.EndEdit();
}
