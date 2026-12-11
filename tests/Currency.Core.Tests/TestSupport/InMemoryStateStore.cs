using System.Text;
using Currency.Core.State;

namespace Currency.Core.Tests.TestSupport;

internal sealed class InMemoryStateStore(byte[]? data = null) : IAppStateStore
{
    public byte[]? Data { get; set; } = data;

    public bool BackedUp { get; private set; }

    public Task<byte[]?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Data);

    public Task WriteAsync(byte[] bytes, CancellationToken cancellationToken)
    {
        Data = bytes;
        return Task.CompletedTask;
    }

    public Task BackupAsync(CancellationToken cancellationToken)
    {
        BackedUp = true;
        return Task.CompletedTask;
    }

    public static InMemoryStateStore WithJson(string json) => new(Encoding.UTF8.GetBytes(json));
}
