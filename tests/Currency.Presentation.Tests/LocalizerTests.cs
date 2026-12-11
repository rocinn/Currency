using System.Globalization;
using Currency.Core.Currencies;
using Currency.Presentation.Localization;

namespace Currency.Presentation.Tests;

public class LocalizerTests
{
    [Theory]
    [InlineData("zh-CN", AppLanguage.ZhHans)]
    [InlineData("zh-Hans-CN", AppLanguage.ZhHans)]
    [InlineData("zh-TW", AppLanguage.ZhHans)]
    [InlineData("en-US", AppLanguage.English)]
    [InlineData("de-DE", AppLanguage.English)]
    public void Chinese_Is_Used_Only_For_Chinese_Systems(string cultureName, AppLanguage expected)
    {
        Assert.Equal(expected, AppLanguageResolver.Resolve(CultureInfo.GetCultureInfo(cultureName)));
    }

    [Fact]
    public void Looks_Up_Strings_And_Currency_Names_In_The_Requested_Language()
    {
        var zh = new Localizer(AppLanguage.ZhHans);
        var en = new Localizer(AppLanguage.English);
        var dollar = CurrencyCatalog.Find("USD")!;

        Assert.Equal("添加币种", zh[StringKeys.AddCurrency]);
        Assert.Equal("Add currency", en[StringKeys.AddCurrency]);
        Assert.Equal("美元", zh.CurrencyName(dollar));
        Assert.Equal("US Dollar", zh.CurrencySecondaryName(dollar));
        Assert.Equal("US Dollar", en.CurrencyName(dollar));
        Assert.Equal("美元", en.CurrencySecondaryName(dollar));
    }

    [Fact]
    public void Formats_Placeholders()
    {
        var en = new Localizer(AppLanguage.English);

        Assert.Equal("1 CNY = 0.1496 USD", en.Format(StringKeys.RateLine, "CNY", "0.1496", "USD"));
        Assert.Equal("Updated 12/10/2026", en.Format(StringKeys.UpdatedAt, "12/10/2026"));
    }

    [Fact]
    public void Formats_Times_In_The_Local_Timezone()
    {
        var zh = new Localizer(AppLanguage.ZhHans);
        var en = new Localizer(AppLanguage.English);
        var instant = new DateTimeOffset(2026, 12, 10, 0, 2, 0, TimeSpan.Zero);

        var zhText = zh.Format(StringKeys.UpdatedAt, zh.FormatTime(instant));
        var enText = en.Format(StringKeys.UpdatedAt, en.FormatTime(instant));

        Assert.StartsWith("更新于 ", zhText);
        Assert.StartsWith("Updated ", enText);
        Assert.Contains("2026", zhText);
        Assert.Contains("2026", enText);
        Assert.Equal(instant.ToLocalTime().ToString("g", CultureInfo.GetCultureInfo("zh-Hans")),
            zhText["更新于 ".Length..]);
    }

    [Fact]
    public void Every_Key_Has_A_Value_In_Both_Languages()
    {
        var keys = typeof(StringKeys)
            .GetFields()
            .Where(field => field.IsLiteral && !field.IsInitOnly)
            .Select(field => (string)field.GetValue(null)!)
            .ToList();

        Assert.NotEmpty(keys);
        foreach (var key in keys)
        {
            Assert.False(string.IsNullOrWhiteSpace(new Localizer(AppLanguage.ZhHans)[key]), key);
            Assert.False(string.IsNullOrWhiteSpace(new Localizer(AppLanguage.English)[key]), key);
        }
    }
}
