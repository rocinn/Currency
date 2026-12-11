using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Currency.Core.Logging;
using Currency.Core.State;
using Currency.Presentation;
using Currency.Presentation.Localization;
using Currency.Presentation.Services;
using Currency.Presentation.ViewModels;
using Semi.Avalonia;
using Ursa.Themes.Semi;

namespace Currency.UI;

/// <summary>
/// 各平台宿主的共同基类：按系统语言设置界面文化和主题文案，创建 Semi 与 Ursa 主题，组装服务。
/// 宿主只要提供一个 <see cref="IAppStateStore"/> 和一个 <see cref="IAppLogger"/>。
/// </summary>
public abstract class CurrencyAppBase : Application
{
    public AppServices Services { get; private set; } = null!;

    public MainViewModel Main { get; private set; } = null!;

    protected void InitializeCurrency(IAppStateStore store, IAppLogger logger)
    {
        var language = AppLanguageResolver.Resolve(CultureInfo.CurrentUICulture);
        var uiCulture = AppLanguageResolver.ToUiCulture(language);
        CultureInfo.CurrentUICulture = uiCulture;
        CultureInfo.DefaultThreadCurrentUICulture = uiCulture;

        var themeLocale = AppLanguageResolver.ToThemeLocale(language);
        var semiTheme = new SemiTheme { Locale = themeLocale };
        var ursaTheme = new UrsaSemiTheme { Locale = themeLocale };
        Styles.Add(semiTheme);
        Styles.Add(ursaTheme);

        Services = AppServices.Create(store, logger, language, CultureInfo.CurrentCulture);
        Services.MainViewModel.Strings.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(Localizer.Language)) return;
            var locale = AppLanguageResolver.ToThemeLocale(Services.MainViewModel.Strings.Language);
            semiTheme.Locale = locale;
            ursaTheme.Locale = locale;
        };
        Main = Services.MainViewModel;
    }
}
