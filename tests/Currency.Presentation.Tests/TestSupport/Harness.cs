using System.Globalization;
using Currency.Core.Exchange;
using Currency.Core.Logging;
using Currency.Core.State;
using Currency.Presentation.Localization;
using Currency.Presentation.Services;
using Currency.Presentation.ViewModels;

namespace Currency.Presentation.Tests.TestSupport;

/// <summary>用假的时钟、假的汇率来源、内存里的状态文件，组装出一个真实的 MainViewModel。</summary>
internal sealed class Harness
{
    public MutableTimeProvider Time { get; } = new(TestSnapshots.Now);

    public FakeRateProvider Primary { get; } = new(ExchangeRateApiProvider.SourceId);

    public FakeRateProvider Fallback { get; } = new(CurrencyApiProvider.SourceId);

    public InMemoryStateStore Store { get; init; } = new();

    public FakeNotifications Notifications { get; } = new();

    public List<string> Log { get; } = [];

    /// <summary>先可选地把一份状态写进存储，再创建 ViewModel 并等它启动完成。</summary>
    public async Task<MainViewModel> CreateViewModelAsync(AppState? saved = null)
    {
        var logger = new CollectingLogger(Log);
        var repository = new StateRepository(Store, () => AppState.CreateDefault("USD"), logger);
        if (saved is not null) await repository.SaveAsync(saved, CancellationToken.None);

        var rates = new ExchangeRateService([Primary, Fallback], Time, logger);
        var state = new AppStateService(repository, logger);
        var viewModel = new MainViewModel(rates, state, new Localizer(AppLanguage.English),
            CultureInfo.GetCultureInfo("en-US"), logger)
        {
            Notifications = Notifications,
        };
        await viewModel.Initialization;
        return viewModel;
    }

    /// <summary>直接从存储里重新读一遍，用来验证落盘结果。</summary>
    public async Task<AppState> ReadSavedStateAsync()
    {
        var repository = new StateRepository(Store, () => AppState.CreateDefault("USD"), NullAppLogger.Instance);
        return (await repository.LoadAsync(CancellationToken.None)).State;
    }

    /// <summary>一份已保存的状态：列表顺序如参数所示，基准是第一个，金额 1，带缓存的快照。</summary>
    public static AppState Saved(params string[] codes) => new(codes, codes[0], 1m, TestSnapshots.Simple());
}
