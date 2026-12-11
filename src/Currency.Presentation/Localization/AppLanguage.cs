using System.Globalization;

namespace Currency.Presentation.Localization;

public enum AppLanguage
{
    ZhHans,
    English,
}

public static class AppLanguageResolver
{
    /// <summary>系统界面语言以 zh 开头就用中文，否则用英文。</summary>
    public static AppLanguage Resolve(CultureInfo uiCulture) =>
        string.Equals(uiCulture.TwoLetterISOLanguageName, "zh", StringComparison.OrdinalIgnoreCase)
            ? AppLanguage.ZhHans
            : AppLanguage.English;

    public static CultureInfo ToUiCulture(AppLanguage language) => new(language == AppLanguage.ZhHans ? "zh-Hans" : "en");

    /// <summary>Semi 和 Ursa 主题自带的控件文案只有 zh-CN 和 en-US 两种可选。</summary>
    public static CultureInfo ToThemeLocale(AppLanguage language) => new(language == AppLanguage.ZhHans ? "zh-CN" : "en-US");
}
