using Currency.Core.Exchange;
using Currency.Core.Logging;

namespace Currency.Presentation.Services;

public sealed record RefreshResult(bool Succeeded, RateProviderErrorKind? ErrorKind);

/// <summary>
/// 依次尝试各个汇率来源，同一时刻只持有一张快照。
/// 还负责三项判定：是否该自动刷新、手动刷新是否在冷却期内、数据是否已过期。
/// </summary>
public sealed class ExchangeRateService(
    IReadOnlyList<IRateProvider> providers,
    TimeProvider timeProvider,
    IAppLogger logger)
{
    /// <summary>快照始终以 USD 为基准，其他币种的比例由表内两个值相除得到。</summary>
    public const string SnapshotBaseCurrency = "USD";

    private static readonly TimeSpan StaleAfter = TimeSpan.FromHours(24);
    private static readonly TimeSpan FallbackRefreshAge = TimeSpan.FromHours(1);

    public RateSnapshot? Snapshot { get; private set; }

    public DateTimeOffset? LastSuccessUtc { get; private set; }

    /// <summary>启动时把缓存里的快照交给服务，之后刷新失败也要保留它。</summary>
    public void AdoptCachedSnapshot(RateSnapshot? snapshot) => Snapshot = snapshot;

    public bool ShouldAutoRefresh()
    {
        var now = timeProvider.GetUtcNow();
        if (Snapshot is null) return true;
        if (Snapshot.NextUpdateUtc is { } next) return now >= next;
        return now - Snapshot.FetchedUtc >= FallbackRefreshAge;
    }

    public bool IsInManualCooldown() =>
        LastSuccessUtc is { } last && timeProvider.GetUtcNow() - last < ManualCooldown;

    public bool IsStale() =>
        Snapshot is { } snapshot && timeProvider.GetUtcNow() - snapshot.AsOfUtc >= StaleAfter;

    public async Task<RefreshResult> RefreshAsync(CancellationToken cancellationToken)
    {
        var order = OrderProviders();
        RateProviderException? lastError = null;
        foreach (var provider in order)
        {
            var started = timeProvider.GetTimestamp();
            try
            {
                var snapshot = await provider.GetLatestAsync(SnapshotBaseCurrency, cancellationToken).ConfigureAwait(false);
                Snapshot = snapshot;
                LastSuccessUtc = timeProvider.GetUtcNow();
                logger.Info($"汇率刷新成功：{provider.Id}，{snapshot.Rates.Count} 条，耗时 {timeProvider.GetElapsedTime(started).TotalMilliseconds:F0} ms");
                return new RefreshResult(Succeeded: true, ErrorKind: null);
            }
            catch (RateProviderException ex)
            {
                lastError = ex;
                logger.Warning($"汇率来源 {provider.Id} 失败：{ex.Kind}。{ex.Message}", ex);
            }
            catch (Exception ex)
            {
                // 提供者内部的意外异常同样按「响应无效」处理，不让它冲垮界面
                lastError = RateProviderException.InvalidData(provider.Id, ex.Message, ex);
                logger.Error($"汇率来源 {provider.Id} 出现意外异常。", ex);
            }
        }

        return new RefreshResult(Succeeded: false, ErrorKind: lastError?.Kind);
    }

    private IEnumerable<IRateProvider> OrderProviders()
    {
        // 主来源公布的停用时间已过，就改为先请求备用来源
        return Snapshot is { EolUtc: { } endOfLife } && timeProvider.GetUtcNow() >= endOfLife
            ? providers.Reverse()
            : providers;
    }

    private static TimeSpan ManualCooldown => TimeSpan.FromSeconds(10);
}
