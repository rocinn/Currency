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
            var toggle = Assert.Single(window.GetVisualDescendants().OfType<Button>(), b => b.Name == "LanguageToggleButton");
            Assert.Same(Application.Current!.FindResource("BorderlessButton"), toggle.Theme);
            Assert.Equal("中", toggle.Content);

            toggle.Command!.Execute(null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("EN", toggle.Content);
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
