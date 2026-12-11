namespace Currency.Core.Exchange;

/// <summary>一次成功获取的完整汇率表，加上来源和时间信息。</summary>
/// <param name="Rates">每 1 单位 <paramref name="BaseCurrency"/> 兑换各币种的数量，只含目录内的代码。</param>
public sealed record RateSnapshot(
    string SourceId,
    string BaseCurrency,
    DateTimeOffset AsOfUtc,
    DateTimeOffset? NextUpdateUtc,
    DateTimeOffset? EolUtc,
    DateTimeOffset FetchedUtc,
    IReadOnlyDictionary<string, decimal> Rates)
{
    /// <summary>基准币种在表内、至少两条、全部为正数，才算有效。</summary>
    public bool IsValid =>
        Rates.Count >= 2 && Rates.ContainsKey(BaseCurrency) && Rates.Values.All(rate => rate > 0);
}
