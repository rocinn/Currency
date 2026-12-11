using Currency.Core.Exchange;
using Currency.Core.Logging;
using Currency.Presentation.Services;
using Currency.Presentation.Tests.TestSupport;
using static Currency.Presentation.Tests.TestSupport.TestSnapshots;

namespace Currency.Presentation.Tests;

public class ExchangeRateServiceTests
{
    private static (ExchangeRateService Service, FakeRateProvider Primary, FakeRateProvider Fallback, MutableTimeProvider Time)
        Create()
    {
        var time = new MutableTimeProvider(Now);
        var primary = new FakeRateProvider(ExchangeRateApiProvider.SourceId);
        var fallback = new FakeRateProvider(CurrencyApiProvider.SourceId);
        return (new ExchangeRateService([primary, fallback], time, NullAppLogger.Instance), primary, fallback, time);
    }

    [Fact]
    public async Task Uses_The_Primary_Source_First()
    {
        var (service, primary, fallback, _) = Create();
        primary.EnqueueSnapshot(Simple());

        var result = await service.RefreshAsync(CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Null(result.ErrorKind);
        Assert.Equal(1, primary.Calls);
        Assert.Equal(0, fallback.Calls);
        Assert.Equal(7m, service.Snapshot!.Rates["CNY"]);
        Assert.Equal("USD", service.Snapshot.BaseCurrency);
    }

    [Fact]
    public async Task Falls_Back_When_The_Primary_Fails()
    {
        var (service, primary, fallback, _) = Create();
        primary.EnqueueError(new RateProviderException(primary.Id, RateProviderErrorKind.RateLimited, "HTTP 429"));
        fallback.EnqueueSnapshot(Simple() with { SourceId = CurrencyApiProvider.SourceId });

        var result = await service.RefreshAsync(CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(CurrencyApiProvider.SourceId, service.Snapshot!.SourceId);
    }

    [Fact]
    public async Task Reports_The_Last_Error_When_All_Sources_Fail()
    {
        var (service, primary, fallback, _) = Create();
        primary.EnqueueError(new RateProviderException(primary.Id, RateProviderErrorKind.RateLimited, "HTTP 429"));
        fallback.EnqueueError(new RateProviderException(fallback.Id, RateProviderErrorKind.Network, "down"));

        var result = await service.RefreshAsync(CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(RateProviderErrorKind.Network, result.ErrorKind);
        Assert.Null(service.Snapshot);
    }

    [Fact]
    public async Task Prefers_The_Fallback_After_The_Primary_s_Announced_End_Of_Life()
    {
        var (service, primary, fallback, _) = Create();
        primary.EnqueueSnapshot(Simple() with { EolUtc = Now.AddDays(-1) });
        await service.RefreshAsync(CancellationToken.None);

        fallback.EnqueueSnapshot(Simple() with { SourceId = CurrencyApiProvider.SourceId });
        await service.RefreshAsync(CancellationToken.None);

        Assert.Equal(1, primary.Calls);     // 第二次没有再请求主来源
        Assert.Equal(1, fallback.Calls);
        Assert.Equal(CurrencyApiProvider.SourceId, service.Snapshot!.SourceId);
    }

    [Fact]
    public void Decides_When_To_Auto_Refresh()
    {
        var (service, _, _, time) = Create();
        Assert.True(service.ShouldAutoRefresh());                 // 没有快照

        service.AdoptCachedSnapshot(Simple());
        Assert.False(service.ShouldAutoRefresh());                // 还没到下一次更新时间
        time.Advance(TimeSpan.FromHours(25));
        Assert.True(service.ShouldAutoRefresh());                 // 过了下一次更新时间

        var (serviceWithoutNext, _, _, timeWithoutNext) = Create();
        serviceWithoutNext.AdoptCachedSnapshot(Simple(withNextUpdate: false));
        Assert.False(serviceWithoutNext.ShouldAutoRefresh());     // 没有 NextUpdateUtc，30 分钟前刚取过
        timeWithoutNext.Advance(TimeSpan.FromMinutes(31));
        Assert.True(serviceWithoutNext.ShouldAutoRefresh());      // 距上次获取满 1 小时
    }

    [Fact]
    public async Task Enforces_A_Ten_Second_Cooldown_After_A_Successful_Refresh()
    {
        var (service, primary, _, time) = Create();
        Assert.False(service.IsInManualCooldown());

        primary.EnqueueSnapshot(Simple());
        await service.RefreshAsync(CancellationToken.None);
        Assert.True(service.IsInManualCooldown());

        time.Advance(TimeSpan.FromSeconds(11));
        Assert.False(service.IsInManualCooldown());
    }

    [Fact]
    public void Flags_Data_Older_Than_24_Hours_As_Stale()
    {
        var (service, _, _, time) = Create();
        service.AdoptCachedSnapshot(Simple() with { AsOfUtc = Now.AddHours(-23) });
        Assert.False(service.IsStale());

        time.Advance(TimeSpan.FromHours(2));
        Assert.True(service.IsStale());
    }
}
