using System.Globalization;
using System.Text.Json;
using Currency.Core.Currencies;

namespace Currency.Core.Exchange;

internal static class RateJson
{
    /// <summary>JSON 数字和字符串都接受，支持科学计数法。</summary>
    public static bool TryGetDecimal(JsonElement element, out decimal value)
    {
        if (element.ValueKind is not (JsonValueKind.Number or JsonValueKind.String))
        {
            value = 0;
            return false;
        }

        var text = element.ValueKind == JsonValueKind.String ? element.GetString() : element.GetRawText();
        return decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    /// <summary>Unix 秒转 UTC 时间。字段缺失、不是数字或为 0 时返回 null。</summary>
    public static DateTimeOffset? UnixSecondsToUtc(JsonElement root, string name)
    {
        if (root.TryGetProperty(name, out var element)
            && element.ValueKind == JsonValueKind.Number
            && element.TryGetInt64(out var seconds)
            && seconds > 0)
        {
            return DateTimeOffset.FromUnixTimeSeconds(seconds);
        }
        return null;
    }

    /// <summary>把一个「币种代码 → 汇率」的对象读成目录内的正数汇率，键统一成大写。</summary>
    public static Dictionary<string, decimal> ReadCatalogRates(JsonElement rates)
    {
        if (rates.ValueKind != JsonValueKind.Object) throw new InvalidOperationException("汇率表不是 JSON 对象。");

        var result = new Dictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var property in rates.EnumerateObject())
        {
            var code = property.Name.ToUpperInvariant();
            if (CurrencyCatalog.Contains(code) && TryGetDecimal(property.Value, out var rate) && rate > 0)
                result[code] = rate;
        }
        return result;
    }
}
