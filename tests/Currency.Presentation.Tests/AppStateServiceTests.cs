using Currency.Core.Logging;
using Currency.Core.State;
using Currency.Presentation.Services;
using Currency.Presentation.Tests.TestSupport;

namespace Currency.Presentation.Tests;

public class AppStateServiceTests
{
    private static AppStateService Create(IAppStateStore store) =>
        new(new StateRepository(store, () => AppState.CreateDefault("USD"), NullAppLogger.Instance), NullAppLogger.Instance);

    [Fact]
    public async Task Saves_Run_One_At_A_Time_In_Call_Order()
    {
        var store = new SlowStore();
        var service = Create(store);

        var first = service.SaveAsync(new AppState(["USD"], "USD", 1m, null));
        var second = service.SaveAsync(new AppState(["EUR"], "EUR", 2m, null));

        Assert.True(await service.FlushAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, store.MaxConcurrent);     // 两次保存没有重叠
        Assert.Equal(2, store.Writes);
        Assert.Equal(TaskStatus.RanToCompletion, first.Status);
        Assert.Equal(TaskStatus.RanToCompletion, second.Status);

        var loaded = await service.LoadAsync(CancellationToken.None);
        Assert.Equal(["EUR"], loaded.State.Currencies);   // 后一次保存的结果留在文件里
        Assert.Equal(2m, loaded.State.BaseAmount);
    }

    [Fact]
    public async Task Flush_Reports_Failure_When_A_Save_Failed()
    {
        var service = Create(new ThrowingStore());

        var save = service.SaveAsync(new AppState([], null, null, null));

        Assert.False(await service.FlushAsync(TimeSpan.FromSeconds(2)));
        await Assert.ThrowsAsync<IOException>(() => save);
    }

    [Fact]
    public async Task Flush_Gives_Up_After_The_Timeout_Without_Waiting_Forever()
    {
        var store = new BlockingStore();
        var service = Create(store);

        var save = service.SaveAsync(new AppState(["USD"], "USD", 1m, null));

        Assert.False(await service.FlushAsync(TimeSpan.FromMilliseconds(50)));
        Assert.False(save.IsCompleted);            // 超时后立刻返回，不等写完

        store.Release();
        await save;
        Assert.True(await service.FlushAsync(TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public async Task Flush_With_Nothing_Pending_Succeeds()
    {
        Assert.True(await Create(new InMemoryStateStore()).FlushAsync(TimeSpan.FromSeconds(2)));
    }
}
