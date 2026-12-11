using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Currency.Presentation.Localization;
using Currency.Presentation.ViewModels;
using Currency.UI.Views;
using Ursa.Controls;

namespace Currency.UI.Tests;

public class AddCurrencyViewSmokeTests
{
    [AvaloniaFact]
    public void Opens_Inside_The_Window_And_Closes_On_Request()
    {
        var window = new Window
        {
            Width = 480,
            Height = 720,
            Content = new OverlayDialogHost { IsAnimationDisabled = true },
        };
        window.Show();

        var viewModel = new AddCurrencyViewModel(new Localizer(AppLanguage.English), ["USD"], rated: null);
        OverlayDialog.ShowCustom<AddCurrencyView, AddCurrencyViewModel>(
            viewModel,
            options: new OverlayDialogOptions { CanLightDismiss = true });
        Dispatcher.UIThread.RunJobs();

        Assert.Single(window.GetVisualDescendants().OfType<AddCurrencyView>());
        Assert.Contains(window.GetVisualDescendants().OfType<TextBox>(), box => box.Name == "SearchBox");
        Assert.Equal(155, viewModel.Results.Count);                       // 列表数据齐全
        Assert.NotEmpty(window.GetVisualDescendants().OfType<ListBoxItem>());   // 列表已虚拟化，只生成可见的那几项

        viewModel.RequestClose();
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(window.GetVisualDescendants().OfType<AddCurrencyView>());
    }
}
