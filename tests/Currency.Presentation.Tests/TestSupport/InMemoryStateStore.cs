using System.Text;
using Currency.Core.State;

namespace Currency.Presentation.Tests.TestSupport;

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

/// <summary>写入总是失败，用来模拟磁盘故障。</summary>
internal sealed class ThrowingStore : IAppStateStore
{
    public Task<byte[]?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<byte[]?>(null);

    public Task WriteAsync(byte[] data, CancellationToken cancellationToken) =>
        throw new IOException("disk is full");

    public Task BackupAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>每次写入都花 20 毫秒，并记录同时进行的写入数，用来验证保存是串行的。</summary>
internal sealed class SlowStore : IAppStateStore
{
    private int _active;

    public int MaxConcurrent { get; private set; }

    public int Writes { get; private set; }

    public byte[]? Data { get; private set; }

    public Task<byte[]?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Data);

    public async Task WriteAsync(byte[] data, CancellationToken cancellationToken)
    {
        var active = Interlocked.Increment(ref _active);
        MaxConcurrent = Math.Max(MaxConcurrent, active);
        await Task.Delay(20, cancellationToken);
        Data = data;
        Writes++;
        Interlocked.Decrement(ref _active);
    }

    public Task BackupAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>写入一直挂起，直到调用 <see cref="Release"/>，用来验证 Flush 的超时。</summary>
internal sealed class BlockingStore : IAppStateStore
{
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Release() => _release.TrySetResult();

    public Task<byte[]?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<byte[]?>(null);

    public Task WriteAsync(byte[] data, CancellationToken cancellationToken) => _release.Task;

    public Task BackupAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
