using System.Net;
using Currency.Core.Exchange;
using Currency.Core.Tests.TestSupport;

namespace Currency.Core.Tests;

public class CurrencyApiProviderTests
{
    // 2026-12-10 实测响应的结构，键是小写币种代码，条目有删减
    private const string Sample = """
        {"date":"2026-12-09","usd":{"usd":1,"cny":6.6746818,"eur":"0.92018093","jpy":161.29042558,"vnd":2.6123e4,"btc":2.0604282E-05,"xau":0.0002644828}}
        """;

    private static readonly DateTimeOffset Fetched = new(2026, 12, 10, 8, 30, 0, TimeSpan.Zero);

    private static CurrencyApiProvider Create(HttpMessageHandler handler) =>
        new(new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan }, new FixedTimeProvider(Fetched));

    [Fact]
    public async Task Parses_Lowercase_Keys_And_Takes_The_Date_As_AsOf()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, Sample);

        var snapshot = await Create(handler).GetLatestAsync("USD", CancellationToken.None);

        Assert.Equal(CurrencyApiProvider.SourceId, snapshot.SourceId);
        Assert.Equal("USD", snapshot.BaseCurrency);
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.Zero), snapshot.AsOfUtc);
        Assert.Null(snapshot.NextUpdateUtc);
        Assert.Null(snapshot.EolUtc);
        Assert.Equal(["CNY", "EUR", "JPY", "USD", "VND"], snapshot.Rates.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(0.92018093m, snapshot.Rates["EUR"]);   // 字符串
        Assert.Equal(26123m, snapshot.Rates["VND"]);        // 科学计数法
        Assert.True(snapshot.IsValid);
    }

    [Fact]
    public async Task Tries_Pages_Dev_First_Then_JsDelivr()
    {
        var handler = new FakeHandler(request => request.RequestUri!.Host.EndsWith("pages.dev", StringComparison.Ordinal)
            ? new HttpResponseMessage(HttpStatusCode.NotFound)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Sample) });

        var snapshot = await Create(handler).GetLatestAsync("USD", CancellationToken.None);

        Assert.Equal(
            ["latest.currency-api.pages.dev", "cdn.jsdelivr.net"],
            handler.Requests.Select(uri => uri.Host));
        Assert.Equal(CurrencyApiProvider.SourceId, snapshot.SourceId);
    }

    [Fact]
    public async Task Throws_The_Last_Error_When_Both_Urls_Fail()
    {
        var handler = new FakeHandler(HttpStatusCode.TooManyRequests, "");

        var exception = await Assert.ThrowsAsync<RateProviderException>(
            () => Create(handler).GetLatestAsync("USD", CancellationToken.None));

        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal(RateProviderErrorKind.RateLimited, exception.Kind);
    }
}
