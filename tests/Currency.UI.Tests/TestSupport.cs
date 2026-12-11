using System.Net;
using System.Text;
using Currency.Core.State;

namespace Currency.UI.Tests;

/// <summary>对所有请求都返回 404，保证测试不联网。</summary>
internal sealed class NotFoundHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class InMemoryStateStore : IAppStateStore
{
    public Task<byte[]?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<byte[]?>(null);

    public Task WriteAsync(byte[] data, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task BackupAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>带一份现成状态文件的内存存储，用来造出「有缓存快照」的场景。</summary>
internal sealed class JsonStateStore(string json) : IAppStateStore
{
    private byte[]? _data = Encoding.UTF8.GetBytes(json);

    public Task<byte[]?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(_data);

    public Task WriteAsync(byte[] data, CancellationToken cancellationToken)
    {
        _data = data;
        return Task.CompletedTask;
    }

    public Task BackupAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
