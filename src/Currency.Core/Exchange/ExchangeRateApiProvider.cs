using System.Text.Json;

namespace Currency.Core.Exchange;

/// <summary>主来源：ExchangeRate-API 开放接口。文档 https://www.exchangerate-api.com/docs/free</summary>
public sealed class ExchangeRateApiProvider(HttpClient http, TimeProvider timeProvider) : IRateProvider
{
    public const string SourceId = "exchange-rate-api-open";

    public string Id => SourceId;

    public async Task<RateSnapshot> GetLatestAsync(string baseCurrency, CancellationToken cancellationToken)
    {
        var url = new Uri($"https://open.er-api.com/v6/latest/{baseCurrency.ToUpperInvariant()}");
        var json = await RateHttp.GetStringAsync(http, SourceId, url, cancellationToken).ConfigureAwait(false);
        return Parse(json, baseCurrency.ToUpperInvariant(), timeProvider.GetUtcNow());
    }

    internal static RateSnapshot Parse(string json, string baseCurrency, DateTimeOffset fetchedUtc)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("result", out var result)
                || result.ValueKind != JsonValueKind.String
                || result.GetString() != "success")
            {
                throw RateProviderException.InvalidData(SourceId, "响应缺少 result=success");
            }

            var snapshot = new RateSnapshot(
                SourceId,
                baseCurrency,
                RateJson.UnixSecondsToUtc(root, "time_last_update_unix") ?? fetchedUtc,
                RateJson.UnixSecondsToUtc(root, "time_next_update_unix"),
                RateJson.UnixSecondsToUtc(root, "time_eol_unix"),
                fetchedUtc,
                RateJson.ReadCatalogRates(root.GetProperty("rates")));

            if (!snapshot.IsValid) throw RateProviderException.InvalidData(SourceId, "汇率表无效");
            return snapshot;
        }
        catch (RateProviderException)
        {
            throw;
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw RateProviderException.InvalidData(SourceId, "响应不是约定的 JSON 结构", ex);
        }
    }
}
