using Currency.Core.Logging;
using Currency.Core.State;

namespace Currency.Presentation.Services;

/// <summary>状态的加载、串行保存和退出前的等待。</summary>
public sealed class AppStateService(StateRepository repository, IAppLogger logger)
{
    private readonly SemaphoreSlim _gate = new(initialCount: 1, maxCount: 1);
    private Task _lastSave = Task.CompletedTask;

    public Task<StateLoadResult> LoadAsync(CancellationToken cancellationToken) =>
        repository.LoadAsync(cancellationToken);

    /// <summary>立即开始一次保存。多次保存按调用顺序串行执行。磁盘故障记入日志并随任务抛出。</summary>
    public Task SaveAsync(AppState state)
    {
        _lastSave = SaveCoreAsync(state);
        return _lastSave;
    }

    /// <summary>等待尚未完成的保存，最多等 <paramref name="timeout"/>。保存成功或本来就没有待写的内容时返回 true。</summary>
    public async Task<bool> FlushAsync(TimeSpan timeout)
    {
        var pending = _lastSave;
        if (!pending.IsCompleted)
        {
            var finished = await Task.WhenAny(pending, Task.Delay(timeout)).ConfigureAwait(false);
            if (finished != pending) return false;   // 超时：不再等它，留给下一次 Flush
        }

        try
        {
            await pending;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private async Task SaveCoreAsync(AppState state)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await repository.SaveAsync(state, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.Error("状态保存失败。", ex);
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }
}
