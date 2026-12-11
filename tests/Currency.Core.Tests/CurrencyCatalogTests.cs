using System.Text.RegularExpressions;
using Currency.Core.Currencies;

namespace Currency.Core.Tests;

public class CurrencyCatalogTests
{
    [Fact]
    public void Contains_Exactly_155_Circulating_Currencies()
    {
        Assert.Equal(155, CurrencyCatalog.All.Count);
    }

    [Fact]
    public void Every_Record_Is_Well_Formed_And_Unique()
    {
        Assert.Equal(CurrencyCatalog.All.Count, CurrencyCatalog.All.Select(c => c.Code).Distinct().Count());
        Assert.All(CurrencyCatalog.All, c =>
        {
            Assert.Matches("^[A-Z]{3}$", c.Code);
            Assert.InRange(c.MinorUnits, 0, 4);
            Assert.False(string.IsNullOrWhiteSpace(c.EnglishName));
            Assert.False(string.IsNullOrWhiteSpace(c.ChineseName));
            Assert.Matches("^[a-z]+(-[a-z]+)*$", c.Pinyin);
            Assert.Equal(string.Concat(c.Pinyin.Split('-').Select(s => s[0])), c.PinyinInitials);
        });
    }

    [Theory]
    [InlineData("XAU")]   // 黄金
    [InlineData("XAG")]   // 白银
    [InlineData("XDR")]   // 特别提款权
    [InlineData("BOV")]   // 基金代码
    [InlineData("USN")]   // 基金代码
    [InlineData("XAD")]   // 记账单位
    [InlineData("XTS")]   // 测试保留
    [InlineData("XXX")]   // 空代码
    public void Non_Circulating_Codes_Are_Excluded(string code)
    {
        Assert.Null(CurrencyCatalog.Find(code));
    }

    [Theory]
    [InlineData("JPY", 0)]
    [InlineData("KWD", 3)]
    [InlineData("CNY", 2)]
    [InlineData("XCG", 2)]   // 2025 年新增的加勒比盾
    public void Minor_Units_Match_Iso_4217(string code, int minorUnits)
    {
        Assert.Equal(minorUnits, CurrencyCatalog.Find(code)!.MinorUnits);
    }

    [Theory]
    [InlineData("日")]
    [InlineData("JPY")]
    [InlineData("jpy")]
    [InlineData("yen")]
    [InlineData("riyuan")]
    [InlineData("ry")]
    public void Search_Finds_Japanese_Yen_By_Any_Field(string query)
    {
        Assert.Contains(CurrencyCatalog.Search(query), c => c.Code == "JPY");
    }

    [Fact]
    public void Search_Ranks_Code_Match_Before_Name_Contains()
    {
        // US 命中 USD 的代码前缀；Russian Ruble 等只是英文名里含有 us
        Assert.Equal("USD", CurrencyCatalog.Search("US")[0].Code);
        Assert.Equal("JPY", CurrencyCatalog.Search("日")[0].Code);
    }

    [Fact]
    public void Empty_Query_Returns_All()
    {
        Assert.Same(CurrencyCatalog.All, CurrencyCatalog.Search(""));
        Assert.Empty(CurrencyCatalog.Search("zzzz-no-such-currency"));
    }
}
