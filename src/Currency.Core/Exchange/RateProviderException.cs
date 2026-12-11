namespace Currency.Core.Exchange;

public enum RateProviderErrorKind
{
    /// <summary>网络不通、超时、DNS 失败。</summary>
    Network,

    /// <summary>被限流（HTTP 429）。</summary>
    RateLimited,

    /// <summary>HTTP 状态不对，或响应内容不符合约定。</summary>
    InvalidResponse,
}

public sealed class RateProviderException(
    string providerId,
    RateProviderErrorKind kind,
    string message,
    Exception? innerException = null)
    : Exception($"{providerId}: {kind}: {message}", innerException)
{
    public string ProviderId { get; } = providerId;

    public RateProviderErrorKind Kind { get; } = kind;

    public static RateProviderException InvalidData(string providerId, string message, Exception? innerException = null) =>
        new(providerId, RateProviderErrorKind.InvalidResponse, message, innerException);
}
