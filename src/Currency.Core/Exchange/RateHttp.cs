using System.Net;
using System.Text;

namespace Currency.Core.Exchange;

/// <summary>两个来源共用的下载逻辑：限流识别、状态检查、2 MB 上限、网络异常归类。</summary>
internal static class RateHttp
{
    public const int MaxResponseBytes = 2 * 1024 * 1024;

    public static async Task<string> GetStringAsync(HttpClient http, string providerId, Uri url, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new RateProviderException(providerId, RateProviderErrorKind.RateLimited, "HTTP 429");
            if (!response.IsSuccessStatusCode)
                throw RateProviderException.InvalidData(providerId, $"HTTP {(int)response.StatusCode}");

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
            {
                buffer.Write(chunk, 0, read);
                if (buffer.Length > MaxResponseBytes)
                    throw RateProviderException.InvalidData(providerId, "响应体超过 2 MB");
            }
            return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
        }
        catch (RateProviderException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            throw new RateProviderException(providerId, RateProviderErrorKind.Network, ex.Message, ex);
        }
    }
}
