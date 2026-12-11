using System.Globalization;
using Currency.Core.Conversion;

namespace Currency.Core.Tests;

public class AmountParserTests
{
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo DeDe = CultureInfo.GetCultureInfo("de-DE");

    [Theory]
    [InlineData("1234", "1234")]
    [InlineData(" 1,234.56 ", "1234.56")]
    [InlineData("１２３．４５", "123.45")]          // 全角数字和全角句点
    [InlineData("－０.５", "-0.5")]                 // 全角负号
    [InlineData("1 234", "1234")]
    [InlineData("1\u00A0234", "1234")]             // 不换行空格
    [InlineData("1'000'000", "1000000")]
    [InlineData("1,234,567.89", "1234567.89")]
    [InlineData("1.234.567,89", "1234567.89")]     // 最后出现的是小数点
    [InlineData(".5", "0.5")]
    public void Parses_Input_On_An_English_System(string text, string expected)
    {
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), AmountParser.Parse(text, EnUs));
    }

    [Theory]
    [InlineData("1,234", "1.234")]                 // 德文系统里逗号是小数点
    [InlineData("1.234", "1234")]                  // 德文系统里句点是千分位
    [InlineData("1.234,56", "1234.56")]
    public void Follows_The_Culture_s_Decimal_Separator(string text, string expected)
    {
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), AmountParser.Parse(text, DeDe));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("1.2.3")]                          // 英文系统下出现两个以上小数点
    [InlineData("12-")]                            // 只允许开头的负号
    [InlineData("1,5 USD")]
    [InlineData("99999999999999999999999999999")]  // 29 位，溢出 decimal
    public void Returns_Null_For_Invalid_Input(string? text)
    {
        Assert.Null(AmountParser.Parse(text, EnUs));
    }

    [Fact]
    public void Rejects_Input_Longer_Than_40_Characters()
    {
        Assert.Equal(
            decimal.Parse(new string('1', 28), CultureInfo.InvariantCulture),
            AmountParser.Parse(new string('1', 28), EnUs));
        Assert.Null(AmountParser.Parse(new string('1', 41), EnUs));
    }

    [Theory]
    [InlineData("１２３", "123")]
    [InlineData("１２．３，４５", "12.3,45")]
    [InlineData("abc", "abc")]
    public void Normalizes_FullWidth_Characters(string input, string expected)
    {
        Assert.Equal(expected, AmountParser.NormalizeWidth(input));
    }

    [Theory]
    [InlineData("1,234.56", ".", "1234.56")]
    [InlineData("1.234.567,89", ".", "1234567.89")]
    [InlineData("1.234", ".", "1.234")]
    [InlineData("1,234", ".", "1234")]
    [InlineData("1.234", ",", "1234")]
    [InlineData("1,234", ",", "1.234")]
    [InlineData("1.2.3", ".", "")]
    [InlineData("abc", ".", "abc")]
    public void Resolves_Separators(string input, string decimalSeparator, string expected)
    {
        Assert.Equal(expected, AmountParser.ResolveSeparators(input, decimalSeparator));
    }
}
