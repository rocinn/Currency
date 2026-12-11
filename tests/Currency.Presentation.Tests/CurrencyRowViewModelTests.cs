using Currency.Core.Currencies;
using Currency.Presentation.Localization;
using Currency.Presentation.Tests.TestSupport;
using Currency.Presentation.ViewModels;

namespace Currency.Presentation.Tests;

public class CurrencyRowViewModelTests
{
    private sealed class NoopHost : ICurrencyRowHost
    {
        public void MoveUp(CurrencyRowViewModel row) { }

        public void MoveDown(CurrencyRowViewModel row) { }

        public void Remove(CurrencyRowViewModel row) { }
    }

    [Fact]
    public void Symbol_Is_Hidden_When_It_Duplicates_The_Code()
    {
        var strings = new Localizer(AppLanguage.English);

        var dollar = new CurrencyRowViewModel(CurrencyCatalog.Find("USD")!, strings, new NoopHost());
        Assert.Equal("$", dollar.SymbolText);
        Assert.True(dollar.HasSymbol);

        var yuan = new CurrencyRowViewModel(CurrencyCatalog.Find("CNY")!, strings, new NoopHost());
        Assert.Equal("CN¥", yuan.SymbolText);

        // UZS 在维基货币符号表里没有独立符号，用的就是 UZS，和代码重复，不再显示一遍
        var uzs = new CurrencyRowViewModel(CurrencyCatalog.Find("UZS")!, strings, new NoopHost());
        Assert.Equal(string.Empty, uzs.SymbolText);
        Assert.False(uzs.HasSymbol);
    }

    [Fact]
    public void DisplayName_Updates_When_Language_Changes()
    {
        var strings = new Localizer(AppLanguage.English);
        var dollar = new CurrencyRowViewModel(CurrencyCatalog.Find("USD")!, strings, new NoopHost());
        Assert.Equal("US Dollar", dollar.DisplayName);

        strings.SetLanguage(AppLanguage.ZhHans);
        Assert.Equal("美元", dollar.DisplayName);

        strings.SetLanguage(AppLanguage.English);
        Assert.Equal("US Dollar", dollar.DisplayName);
    }

    [Fact]
    public void Every_Currency_Has_A_Symbol_And_Wikipedia_Symbols_Are_Populated()
    {
        Assert.All(CurrencyCatalog.All, currency => Assert.False(string.IsNullOrWhiteSpace(currency.Symbol), currency.Code));

        Assert.Equal("؋", CurrencyCatalog.Find("AFN")!.Symbol);
        Assert.Equal("د.ا", CurrencyCatalog.Find("AED")!.Symbol);
        Assert.Equal("R", CurrencyCatalog.Find("ZAR")!.Symbol);
        Assert.Equal("₺", CurrencyCatalog.Find("TRY")!.Symbol);
        Assert.Equal("₡", CurrencyCatalog.Find("SVC")!.Symbol);
        Assert.Equal("ج.س", CurrencyCatalog.Find("SDG")!.Symbol);
        Assert.Equal("ZiG", CurrencyCatalog.Find("ZWG")!.Symbol);
        Assert.Equal("Bs", CurrencyCatalog.Find("VES")!.Symbol);
        Assert.Equal("Bs", CurrencyCatalog.Find("VED")!.Symbol);
    }
}
