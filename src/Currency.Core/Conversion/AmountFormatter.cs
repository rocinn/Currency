using System.Globalization;

namespace Currency.Core.Conversion;

/// <summary>金额显示：至少保留 4 位有效数字，不小于币种小数位，最多 8 位小数。</summary>
public static class AmountFormatter
{
    private const int MinSignificantDigits = 4;
    private const int MaxDecimals = 8;

    public static int GetDecimals(decimal value, int minorUnits)
    {
        var absolute = Math.Abs(value);
        if (absolute == 0) return Math.Clamp(minorUnits, 0, MaxDecimals);

        // 保留 4 位有效数字所需的小数位 = 3 - 数量级。例如 24.089 数量级是 1，需要 2 位。
        var magnitude = (int)Math.Floor(Math.Log10((double)absolute));
        return Math.Clamp(Math.Max(minorUnits, MinSignificantDigits - 1 - magnitude), 0, MaxDecimals);
    }

    /// <summary>四舍五入，千分位和小数点符号随文化。</summary>
    public static string Format(decimal value, int minorUnits, CultureInfo culture) =>
        value.ToString("N" + GetDecimals(value, minorUnits), culture);
}
