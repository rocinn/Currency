using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Currency.Presentation.ViewModels;

namespace Currency.UI.Views;

public partial class CurrencyRowView : UserControl
{
    public CurrencyRowView()
    {
        InitializeComponent();
    }

    private CurrencyRowViewModel? ViewModel => DataContext as CurrencyRowViewModel;

    private void OnAmountBoxGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (sender is not TextBox box) return;
        ViewModel?.BeginEdit();
        box.SelectAll();   // 聚焦时全选，直接输入即可替换
    }

    private void OnAmountBoxLostFocus(object? sender, RoutedEventArgs e) => ViewModel?.EndEdit();

    // 菜单是弹出层，不继承行的 DataContext，打开前手动设上
    private void OnContextMenuOpening(object? sender, CancelEventArgs e)
    {
        if (sender is ContextMenu menu) menu.DataContext = ViewModel;
    }

    // 「⋯」按钮打开和右键同一个菜单。
    // ContextMenu.Open 只能传菜单所依附的那个控件，这里是 RowRoot，不是按钮。
    private void OnMoreClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control button || this.FindControl<Grid>("RowRoot") is not { } root) return;
        var menu = root.ContextMenu;
        if (menu is null) return;
        menu.DataContext = ViewModel;
        menu.Open(root);
    }
}
