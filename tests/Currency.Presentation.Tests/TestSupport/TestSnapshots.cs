using Currency.Core.Exchange;

namespace Currency.Presentation.Tests.TestSupport;

internal static class TestSnapshots
{
    /// <summary>测试里的「现在」，2026-12-10 08:30 UTC。</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 10, 8, 30, 0, TimeSpan.Zero);

    /// <summary>
    /// USD=1、CNY=7、JPY=100、EUR=0.5，方便心算。
    /// 数据更新时间是 30 分钟前的整点，下次更新在 24 小时后，所以不会触发自动刷新。
    /// </summary>
    public static RateSnapshot Simple(bool withNextUpdate = true) => new(
        ExchangeRateApiProvider.SourceId,
        "USD",
        Now.AddHours(-8.5),
        withNextUpdate ? Now.AddHours(24) : null,
        EolUtc: null,
        FetchedUtc: Now.AddMinutes(-30),
        new Dictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["USD"] = 1m,
            ["CNY"] = 7m,
            ["JPY"] = 100m,
            ["EUR"] = 0.5m,
        });
}
