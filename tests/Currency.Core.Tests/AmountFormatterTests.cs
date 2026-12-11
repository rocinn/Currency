using System.Globalization;
using Currency.Core.Conversion;

namespace Currency.Core.Tests;

public class AmountFormatterTests
{
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");

    [Theory]
    [InlineData("24.089", 0, 2)]         // 至少 4 位有效数字
    [InlineData("2408904.33", 0, 0)]     // 位数够时用币种小数位
    [InlineData("149.4601", 2, 2)]
    [InlineData("0.149512", 2, 4)]
    [InlineData("2.5", 0, 3)]
    [InlineData("0", 3, 3)]              // 0 用币种小数位
    [InlineData("0.0000137", 2, 8)]      // 上限 8 位
    public void Chooses_The_Smallest_Decimals_With_Four_Significant_Digits(string value, int minorUnits, int expected)
    {
        Assert.Equal(expected, AmountFormatter.GetDecimals(decimal.Parse(value, CultureInfo.InvariantCulture), minorUnits));
    }

    [Theory]
    [InlineData("24.089", 0, "24.09")]
    [InlineData("2408904.33", 0, "2,408,904")]
    [InlineData("149.4601", 2, "149.46")]
    [InlineData("0.149512", 2, "0.1495")]
    [InlineData("2.5", 0, "2.500")]
    [InlineData("0", 2, "0.00")]
    [InlineData("0", 0, "0")]
    [InlineData("1000", 2, "1,000.00")]
    [InlineData("0.0000137", 2, "0.00001370")]
    [InlineData("-149.4601", 2, "-149.46")]
    [InlineData("999.995", 2, "1,000.00")]       // 四舍五入，不是银行家舍入
    public void Formats_With_Group_Separators(string value, int minorUnits, string expected)
    {
        Assert.Equal(expected, AmountFormatter.Format(decimal.Parse(value, CultureInfo.InvariantCulture), minorUnits, EnUs));
    }
}
