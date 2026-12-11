namespace Currency.Core.Currencies;

/// <summary>全部币种的只读目录，带搜索。</summary>
public static class CurrencyCatalog
{
    private static readonly Lazy<IReadOnlyList<CurrencyInfo>> LazyAll = new(Load);

    private static readonly Lazy<IReadOnlyDictionary<string, CurrencyInfo>> LazyByCode =
        new(() => All.ToDictionary(c => c.Code, StringComparer.Ordinal));

    public static IReadOnlyList<CurrencyInfo> All => LazyAll.Value;

    public static CurrencyInfo? Find(string? code) =>
        code is not null && LazyByCode.Value.TryGetValue(code, out var info) ? info : null;

    public static bool Contains(string? code) => Find(code) is not null;

    /// <summary>
    /// 按代码、中文名、英文名、全拼、拼音首字母搜索。
    /// 排序：代码完全匹配最先，其后依次是代码前缀、中文名前缀、英文名前缀、拼音前缀，最后是其余包含项。
    /// </summary>
    public static IReadOnlyList<CurrencyInfo> Search(string? query)
    {
        var text = (query ?? string.Empty).Trim();
        if (text.Length == 0) return All;

        var upper = text.ToUpperInvariant();
        var lower = text.ToLowerInvariant().Replace("-", string.Empty);

        return All
            .Select(info => (Info: info, Rank: Rank(info, upper, lower)))
            .Where(item => item.Rank >= 0)
            .OrderBy(item => item.Rank)
            .ThenBy(item => item.Info.Code, StringComparer.Ordinal)
            .Select(item => item.Info)
            .ToArray();
    }

    private static int Rank(CurrencyInfo info, string upper, string lower)
    {
        if (info.Code == upper) return 0;
        if (info.Code.StartsWith(upper, StringComparison.Ordinal)) return 1;
        if (info.ChineseName.StartsWith(upper, StringComparison.Ordinal)) return 2;
        if (info.EnglishName.ToUpperInvariant().StartsWith(upper, StringComparison.Ordinal)) return 3;
        if (info.Pinyin.Replace("-", string.Empty).StartsWith(lower, StringComparison.Ordinal)) return 4;
        if (info.PinyinInitials.StartsWith(lower, StringComparison.Ordinal)) return 4;
        if (info.ChineseName.Contains(upper, StringComparison.Ordinal)) return 5;
        if (info.EnglishName.Contains(upper, StringComparison.OrdinalIgnoreCase)) return 5;
        return -1;
    }

    private static IReadOnlyList<CurrencyInfo> Load()
    {
        var items = CurrencyCatalogData.Items;
        if (items.Length == 0) throw new InvalidOperationException("币种目录为空，请检查 data/currencies.csv。");
        if (items.Select(c => c.Code).Distinct().Count() != items.Length)
            throw new InvalidOperationException("币种目录里有重复代码，请检查 data/currencies.csv。");
        return items.OrderBy(c => c.Code, StringComparer.Ordinal).ToArray();
    }
}
