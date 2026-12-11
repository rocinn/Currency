using System.Net;
using Currency.Core.Exchange;
using Currency.Core.Tests.TestSupport;

namespace Currency.Core.Tests;

public class ExchangeRateApiProviderTests
{
    // 2026-12-10 实测响应的结构，条目有删减
    private const string Sample = """
        {
          "result": "success",
          "provider": "https://www.exchangerate-api.com",
          "time_last_update_unix": 1796860952,
          "time_next_update_unix": 1796947352,
          "time_eol_unix": 0,
          "base_code": "USD",
          "rates": { "USD": 1, "CNY": 6.68555, "EUR": "0.919055", "JPY": 161.117008, "BTC": 2.0604282e-05, "XXX": 5, "TWD": "33.03" }
        }
        """;

    private static readonly DateTimeOffset Fetched = new(2026, 12, 10, 8, 30, 0, TimeSpan.Zero);

    private static ExchangeRateApiProvider Create(HttpMessageHandler handler) =>
        new(new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan }, new FixedTimeProvider(Fetched));

    [Fact]
    public async Task Parses_A_Successful_Response()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, Sample);

        var snapshot = await Create(handler).GetLatestAsync("USD", CancellationToken.None);

        Assert.Equal(ExchangeRateApiProvider.SourceId, snapshot.SourceId);
        Assert.Equal("USD", snapshot.BaseCurrency);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 0, 2, 32, TimeSpan.Zero), snapshot.AsOfUtc);
        Assert.Equal(new DateTimeOffset(2026, 12, 11, 0, 2, 32, TimeSpan.Zero), snapshot.NextUpdateUtc);
        Assert.Null(snapshot.EolUtc);   // time_eol_unix 为 0 表示没有公布停用时间
        Assert.Equal(Fetched, snapshot.FetchedUtc);
        // 目录外的 BTC、XXX 被忽略；JSON 数字和字符串都能解析
        Assert.Equal(["CNY", "EUR", "JPY", "TWD", "USD"], snapshot.Rates.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(6.68555m, snapshot.Rates["CNY"]);
        Assert.Equal(0.919055m, snapshot.Rates["EUR"]);
        Assert.Equal(161.117008m, snapshot.Rates["JPY"]);
        Assert.True(snapshot.IsValid);
        Assert.Equal(new Uri("https://open.er-api.com/v6/latest/USD"), Assert.Single(handler.Requests));
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, RateProviderErrorKind.RateLimited)]
    [InlineData(HttpStatusCode.InternalServerError, RateProviderErrorKind.InvalidResponse)]
    [InlineData(HttpStatusCode.Forbidden, RateProviderErrorKind.InvalidResponse)]
    public async Task Maps_Http_Status_To_Error_Kinds(HttpStatusCode status, RateProviderErrorKind kind)
    {
        var exception = await Assert.ThrowsAsync<RateProviderException>(
            () => Create(new FakeHandler(status, "")).GetLatestAsync("USD", CancellationToken.None));

        Assert.Equal(kind, exception.Kind);
        Assert.Equal(ExchangeRateApiProvider.SourceId, exception.ProviderId);
    }

    [Theory]
    [InlineData("""{"result":"error","error-type":"unsupported-code"}""")]
    [InlineData("""{"result":"success","base_code":"USD","rates":{"EUR":0.9}}""")]          // 缺基准币种
    [InlineData("""{"result":"success","base_code":"USD","rates":{"USD":1}}""")]            // 少于两条
    [InlineData("""{"result":"success","base_code":"USD","rates":{"USD":1,"CNY":-5}}""")]   // 非正数被丢弃后不足两条
    [InlineData("not json")]
    [InlineData("""{"result":"success"}""")]                                               // 缺 rates
    public async Task Rejects_Malformed_Responses(string body)
    {
        var exception = await Assert.ThrowsAsync<RateProviderException>(
            () => Create(new FakeHandler(HttpStatusCode.OK, body)).GetLatestAsync("USD", CancellationToken.None));

        Assert.Equal(RateProviderErrorKind.InvalidResponse, exception.Kind);
    }

    [Fact]
    public async Task Reports_Network_Failures()
    {
        var handler = new FakeHandler(_ => throw new HttpRequestException("simulated failure"));

        var exception = await Assert.ThrowsAsync<RateProviderException>(
            () => Create(handler).GetLatestAsync("USD", CancellationToken.None));

        Assert.Equal(RateProviderErrorKind.Network, exception.Kind);
    }

    [Fact]
    public async Task Treats_Timeout_As_A_Network_Error()
    {
        var handler = new FakeHandler(_ => throw new TaskCanceledException("simulated timeout"));

        var exception = await Assert.ThrowsAsync<RateProviderException>(
            () => Create(handler).GetLatestAsync("USD", CancellationToken.None));

        Assert.Equal(RateProviderErrorKind.Network, exception.Kind);
    }

    [Fact]
    public async Task Rejects_Response_Larger_Than_2_MB()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, new string('x', 2 * 1024 * 1024 + 1));

        var exception = await Assert.ThrowsAsync<RateProviderException>(
            () => Create(handler).GetLatestAsync("USD", CancellationToken.None));

        Assert.Equal(RateProviderErrorKind.InvalidResponse, exception.Kind);
    }
}
