namespace Currency.Core.Exchange;

public interface IRateProvider
{
    /// <summary>来源标识，写进快照并在界面上显示。</summary>
    string Id { get; }

    /// <summary>获取一张以 <paramref name="baseCurrency"/> 为基准的完整汇率表。失败时抛 <see cref="RateProviderException"/>。</summary>
    Task<RateSnapshot> GetLatestAsync(string baseCurrency, CancellationToken cancellationToken);
}
