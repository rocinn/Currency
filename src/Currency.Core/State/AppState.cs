using Currency.Core.Currencies;
using Currency.Core.Exchange;

namespace Currency.Core.State;

/// <summary>需要跨重启保留的全部状态。</summary>
/// <param name="Language">界面语言代码（"zh-Hans" 或 "en"），null 表示未手动设置。</param>
/// <param name="Mode">null 或 "base" 为等值换算；"compare" 为折算比价。</param>
/// <param name="CompareTarget">折算比价的目标币种代码，加载时保证在列表中或为空列表时的 null。</param>
/// <param name="CompareAmounts">折算比价模式下各币种输入的正数金额。</param>
public sealed record AppState(
    IReadOnlyList<string> Currencies,
    string? BaseCurrency,
    decimal? BaseAmount,
    RateSnapshot? CachedSnapshot,
    string? Language = null,
    string? Mode = null,
    string? CompareTarget = null,
    IReadOnlyDictionary<string, decimal>? CompareAmounts = null)
{
    private static readonly string[] DefaultMajors = ["USD", "EUR", "JPY", "GBP", "HKD"];

    /// <summary>默认列表：系统地区的货币排第一，加上几种主要货币，基准金额为 1。</summary>
    public static AppState CreateDefault(string? systemCurrencyCode)
    {
        var order = new List<string>();
        Add(systemCurrencyCode is { Length: 3 } ? systemCurrencyCode.ToUpperInvariant() : "USD");
        foreach (var code in DefaultMajors) Add(code);
        return new AppState(order, order[0], 1m, null);

        void Add(string code)
        {
            if (CurrencyCatalog.Contains(code) && !order.Contains(code)) order.Add(code);
        }
    }
}
