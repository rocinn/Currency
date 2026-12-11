using System.Globalization;
using System.Text.Json;

namespace Currency.Core.Exchange;

/// <summary>备用来源：currency-api 的静态文件。文档 https://github.com/fawazahmed0/exchange-api</summary>
public sealed class CurrencyApiProvider(HttpClient http, TimeProvider timeProvider) : IRateProvider
{
    public const string SourceId = "currency-api";

    public string Id => SourceId;

    /// <summary>按顺序尝试：先 pages.dev（2026-12-10 实测可用），再 jsDelivr。</summary>
    internal static Uri[] BuildUrls(string baseCurrency)
    {
        var code = baseCurrency.ToLowerInvariant();
        return
        [
            new Uri($"https://latest.currency-api.pages.dev/v1/currencies/{code}.json"),
            new Uri($"https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/{code}.json"),
        ];
    }

    public async Task<RateSnapshot> GetLatestAsync(string baseCurrency, CancellationToken cancellationToken)
    {
        var lastError = default(RateProviderException);
        foreach (var url in BuildUrls(baseCurrency))
        {
            string json;
            try
            {
                json = await RateHttp.GetStringAsync(http, SourceId, url, cancellationToken).ConfigureAwait(false);
            }
            catch (RateProviderException ex)
            {
                lastError = ex;
                continue;
            }
            return Parse(json, baseCurrency.ToUpperInvariant(), timeProvider.GetUtcNow());
        }

        throw lastError ?? new RateProviderException(SourceId, RateProviderErrorKind.Network, "没有可用的地址");
    }

    internal static RateSnapshot Parse(string json, string baseCurrency, DateTimeOffset fetchedUtc)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var rates = RateJson.ReadCatalogRates(root.GetProperty(baseCurrency.ToLowerInvariant()));

            var asOfUtc = new DateTimeOffset(fetchedUtc.UtcDateTime.Date, TimeSpan.Zero);
            if (root.TryGetProperty("date", out var date) && date.ValueKind == JsonValueKind.String)
            {
                var format = "yyyy-MM-dd";
                if (!DateTimeOffset.TryParseExact(date.GetString(), format, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
                {
                    throw RateProviderException.InvalidData(SourceId, "date 不是 yyyy-MM-dd 格式");
                }
                asOfUtc = parsed;
            }

            var snapshot = new RateSnapshot(SourceId, baseCurrency, asOfUtc, NextUpdateUtc: null, EolUtc: null, fetchedUtc, rates);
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
