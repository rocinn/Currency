using System.Globalization;
using System.Text;

namespace Currency.Core.Conversion;

/// <summary>把用户在金额框里输入的文本解析成 decimal。规则见设计文档 5.4 节。</summary>
public static class AmountParser
{
    private const int MaxLength = 40;

    private static readonly char[] GroupSeparators = [' ', '\u00A0', '\u202F', '_', '\'', '\u2019'];

    /// <summary>解析失败、为空或溢出时返回 null。</summary>
    public static decimal? Parse(string? text, CultureInfo culture)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxLength) return null;

        var normalized = NormalizeWidth(text.Trim());
        normalized = RemoveCharacters(normalized, GroupSeparators);
        normalized = ResolveSeparators(normalized, culture.NumberFormat.NumberDecimalSeparator);
        if (normalized.Length == 0) return null;

        var styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        return decimal.TryParse(normalized, styles, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    /// <summary>全角数字、全角句点、全角逗号、全角负号转成半角。</summary>
    internal static string NormalizeWidth(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (c is >= '\uFF10' and <= '\uFF19') builder.Append((char)(c - '\uFF10' + '0'));
            else if (c == '\uFF0E') builder.Append('.');
            else if (c == '\uFF0C') builder.Append(',');
            else if (c == '\uFF0D') builder.Append('-');
            else builder.Append(c);
        }
        return builder.ToString();
    }

    /// <summary>
    /// 逗号和句点同时出现时，最后出现的那一个是小数点，另一种全部删除。
    /// 只出现一种时，它与当前文化的小数点相同才保留，否则视为千分位全部删除。
    /// 保留的小数点出现两次以上视为无效，返回空字符串。
    /// </summary>
    internal static string ResolveSeparators(string text, string decimalSeparator)
    {
        var lastDot = text.LastIndexOf('.');
        var lastComma = text.LastIndexOf(',');
        char? decimalChar;
        if (lastDot >= 0 && lastComma >= 0) decimalChar = lastDot > lastComma ? '.' : ',';
        else if (lastDot >= 0) decimalChar = decimalSeparator == "." ? '.' : null;
        else if (lastComma >= 0) decimalChar = decimalSeparator == "," ? ',' : null;
        else return text;

        var remove = decimalChar is null
            ? (lastDot >= 0 ? '.' : ',')
            : (decimalChar == '.' ? ',' : '.');

        var builder = new StringBuilder(text.Length);
        var decimalCount = 0;
        foreach (var c in text)
        {
            if (c == remove) continue;
            if (c == decimalChar)
            {
                decimalCount++;
                builder.Append('.');
            }
            else builder.Append(c);
        }
        return decimalCount <= 1 ? builder.ToString() : string.Empty;
    }

    private static string RemoveCharacters(string text, char[] characters)
    {
        if (text.IndexOfAny(characters) < 0) return text;
        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (Array.IndexOf(characters, c) < 0) builder.Append(c);
        }
        return builder.ToString();
    }
}
