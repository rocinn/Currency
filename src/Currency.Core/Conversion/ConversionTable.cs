using Currency.Core.Exchange;

namespace Currency.Core.Conversion;

/// <summary>以某个基准币种为准的折算系数表：1 单位基准币能换多少行币种。</summary>
public sealed class ConversionTable
{
    private readonly IReadOnlyDictionary<string, decimal> _factors;

    private ConversionTable(string baseCurrency, IReadOnlyDictionary<string, decimal> factors)
    {
        BaseCurrency = baseCurrency;
        _factors = factors;
    }

    public string BaseCurrency { get; }

    /// <summary>1 单位基准币能换多少个单位的 <paramref name="currencyCode"/>。</summary>
    public decimal this[string currencyCode] => _factors[currencyCode];

    public bool Contains(string currencyCode) => _factors.ContainsKey(currencyCode);

    public static bool TryCreate(RateSnapshot? snapshot, string baseCurrency, out ConversionTable? table)
    {
        table = null;
        if (snapshot is null || !snapshot.IsValid
            || !snapshot.Rates.TryGetValue(baseCurrency, out var baseRate) || baseRate <= 0)
        {
            return false;
        }

        var factors = snapshot.Rates.ToDictionary(pair => pair.Key, pair => pair.Value / baseRate, StringComparer.Ordinal);
        factors[baseCurrency] = 1m;
        table = new ConversionTable(baseCurrency, factors);
        return true;
    }
}
