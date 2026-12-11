using Currency.Core.Exchange;

namespace Currency.Presentation.Services;

/// <summary>状态栏上来源的链接文字和地址。主来源的链接文字是对方条款要求的署名原文，不翻译。</summary>
public static class SourceLinks
{
    public static string TextFor(string sourceId) =>
        sourceId == CurrencyApiProvider.SourceId ? "currency-api" : "Rates By Exchange Rate API";

    public static Uri UriFor(string sourceId) =>
        sourceId == CurrencyApiProvider.SourceId
            ? new Uri("https://github.com/fawazahmed0/exchange-api")
            : new Uri("https://www.exchangerate-api.com");
}
