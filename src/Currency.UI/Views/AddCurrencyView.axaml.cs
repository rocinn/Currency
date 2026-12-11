using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Currency.Presentation.ViewModels;
using Ursa.Controls;

namespace Currency.UI.Views;

public partial class AddCurrencyView : UserControl
{
    public AddCurrencyView()
    {
        InitializeComponent();
        ResultList.SelectionChanged += (_, _) =>
        {
            if (ResultList.SelectedItem is { } item) ResultList.ScrollIntoView(item);
        };
    }

    private AddCurrencyViewModel? ViewModel => DataContext as AddCurrencyViewModel;

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        (DataContext as IDisposable)?.Dispose();
    }

    // 键盘操作都发生在搜索框里：输入即搜索，所以焦点始终留在搜索框
    private void OnSearchBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (ViewModel is not { } viewModel) return;
        switch (e.Key)
        {
            case Key.Down:
                viewModel.MoveSelection(1);
                e.Handled = true;
                break;
            case Key.Up:
                viewModel.MoveSelection(-1);
                e.Handled = true;
                break;
            case Key.Enter:
                if (viewModel.AddSelectedCommand.CanExecute(null)) viewModel.AddSelectedCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Escape:
                viewModel.RequestClose();
                e.Handled = true;
                break;
        }
    }

    // 焦点不在搜索框时（例如在列表上）Esc 也能关闭
    private void OnViewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        ViewModel?.RequestClose();
        e.Handled = true;
    }

    // 单击即添加
    private void OnResultListTapped(object? sender, TappedEventArgs e)
    {
        if (ViewModel is { } viewModel && viewModel.AddSelectedCommand.CanExecute(null))
        {
            viewModel.AddSelectedCommand.Execute(null);
        }
    }

    // ViewModel 只发出关闭请求，真正的关闭由界面层完成：
    // 找到包着本视图的 Ursa 对话框控件并关闭它
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (ViewModel is { } viewModel)
        {
            viewModel.CloseRequested += (_, _) => this.FindAncestorOfType<CustomDialogControl>()?.Close();
        }
    }
}
