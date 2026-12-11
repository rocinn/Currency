using System.Globalization;
using System.Resources;
using CommunityToolkit.Mvvm.ComponentModel;
using Currency.Core.Currencies;

namespace Currency.Presentation.Localization;

/// <summary>按当前语言取文案。语言切换时触发全量属性通知，界面上的 Strings[Key] 绑定自动刷新。</summary>
public sealed class Localizer : ObservableObject
{
    private static readonly ResourceManager Manager =
        new("Currency.Presentation.Localization.Strings", typeof(Localizer).Assembly);

    private CultureInfo _culture;

    public Localizer(AppLanguage language)
    {
        Language = language;
        _culture = AppLanguageResolver.ToUiCulture(language);
    }

    public AppLanguage Language { get; private set; }

    /// <summary>切换语言并通知所有绑定。相同语言重复设置时不触发通知。</summary>
    public void SetLanguage(AppLanguage language)
    {
        if (language == Language) return;
        Language = language;
        _culture = AppLanguageResolver.ToUiCulture(language);
        OnPropertyChanged(string.Empty);
        OnPropertyChanged(nameof(Language));
    }

    /// <summary>缺少译文时回退到英文，键名不存在时返回键名本身。</summary>
    public string this[string key] => Manager.GetString(key, _culture) ?? key;

    public string Format(string key, params object[] args) => string.Format(_culture, this[key], args);

    public string CurrencyName(CurrencyInfo currency) =>
        Language == AppLanguage.ZhHans ? currency.ChineseName : currency.EnglishName;

    /// <summary>另一种语言的币种名，显示在添加对话框里帮助辨认。</summary>
    public string CurrencySecondaryName(CurrencyInfo currency) =>
        Language == AppLanguage.ZhHans ? currency.EnglishName : currency.ChineseName;

    /// <summary>本地时间的短日期加短时间，例如 2026/12/10 8:02。</summary>
    public string FormatTime(DateTimeOffset value) => value.ToLocalTime().ToString("g", _culture);
}
