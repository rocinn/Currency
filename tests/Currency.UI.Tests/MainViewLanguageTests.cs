using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Currency.Core.Logging;
using Currency.Core.State;
using Currency.Presentation;
using Currency.Presentation.Localization;
using Currency.UI.Views;

namespace Currency.UI.Tests;

public class MainViewLanguageTests
{
    [AvaloniaFact]
    public async Task Toolbar_Button_Toggles_Interface_Language_And_Theme_Locale()
    {
        var services = AppServices.Create(
            new InMemoryStateStore(),
            NullAppLogger.Instance,
            AppLanguage.English,
            CultureInfo.GetCultureInfo("en-US"),
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 8, 30, 0, TimeSpan.Zero)),
            new NotFoundHandler());
        await services.MainViewModel.Initialization;

        // 模拟 CurrencyAppBase 中的主题挂载与订阅逻辑
        var semiTheme = new Semi.Avalonia.SemiTheme { Locale = new CultureInfo("en-US") };
        var ursaTheme = new Ursa.Themes.Semi.UrsaSemiTheme { Locale = new CultureInfo("en-US") };
        Application.Current!.Styles.Add(semiTheme);
        Application.Current!.Styles.Add(ursaTheme);
        services.MainViewModel.Strings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Localizer.Language))
            {
                var locale = AppLanguageResolver.ToThemeLocale(services.MainViewModel.Strings.Language);
                semiTheme.Locale = locale;
                ursaTheme.Locale = locale;
            }
        };

        var window = new Window { Content = new MainView { DataContext = services.MainViewModel } };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        try
        {
            var dropdown = Assert.Single(window.GetVisualDescendants().OfType<Button>(), b => b.Name == "LanguageDropDownButton");
            Assert.Same(Application.Current!.FindResource("BorderlessButton"), dropdown.Theme);

            var flyout = Assert.IsType<MenuFlyout>(dropdown.Flyout);
            var menuItems = flyout.Items.OfType<MenuItem>().ToList();
            Assert.Equal(2, menuItems.Count);
            Assert.Equal("简体中文", menuItems[0].Header);
            Assert.Equal("English", menuItems[1].Header);

            flyout.ShowAt(dropdown);
            Dispatcher.UIThread.RunJobs();

            Assert.False(menuItems[0].IsChecked);
            Assert.True(menuItems[1].IsChecked);
            Assert.Equal("English", services.MainViewModel.CurrentLanguageName);

            menuItems[0].Command!.Execute(menuItems[0].CommandParameter);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("简体中文", services.MainViewModel.CurrentLanguageName);
            Assert.True(menuItems[0].IsChecked);
            Assert.False(menuItems[1].IsChecked);

            flyout.Hide();
            Dispatcher.UIThread.RunJobs();
            flyout.ShowAt(dropdown);
            Dispatcher.UIThread.RunJobs();

            Assert.True(menuItems[0].IsChecked);
            Assert.False(menuItems[1].IsChecked);

            flyout.Hide();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new CultureInfo("zh-CN"), semiTheme.Locale);
            Assert.Equal(new CultureInfo("zh-CN"), ursaTheme.Locale);
            Assert.Contains(window.GetVisualDescendants().OfType<Button>(), b => Equals(b.Content, "添加币种"));
            Assert.Equal("美元", services.MainViewModel.Rows[0].DisplayName);
        }
        finally
        {
            window.Close();
            Application.Current!.Styles.Remove(semiTheme);
            Application.Current!.Styles.Remove(ursaTheme);
        }
    }
}
