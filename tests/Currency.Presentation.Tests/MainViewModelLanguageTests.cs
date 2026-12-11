using System.Globalization;
using Currency.Core.Exchange;
using Currency.Core.State;
using Currency.Presentation.Localization;
using Currency.Presentation.Services;
using Currency.Presentation.Tests.TestSupport;
using Currency.Presentation.ViewModels;

namespace Currency.Presentation.Tests;

public class MainViewModelLanguageTests
{
    [Fact]
    public async Task Startup_Applies_Saved_Language_Over_The_Initial_One()
    {
        var saved = Harness.Saved("CNY", "USD") with { Language = "zh-Hans" };

        var viewModel = await new Harness().CreateViewModelAsync(saved);

        Assert.Equal(AppLanguage.ZhHans, viewModel.Strings.Language);
        Assert.Equal("人民币", viewModel.Rows[0].DisplayName);
        Assert.Equal("美元", viewModel.Rows[1].DisplayName);
        Assert.Equal("简体中文", viewModel.CurrentLanguageName);
        Assert.True(viewModel.IsZhHansSelected);
        Assert.False(viewModel.IsEnglishSelected);
        Assert.StartsWith("更新于 ", viewModel.StatusText);
    }

    [Fact]
    public async Task Startup_Without_Saved_Language_Keeps_The_Initial_Language()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Harness.Saved("CNY", "USD"));

        Assert.Equal(AppLanguage.English, viewModel.Strings.Language);
        Assert.Equal("English", viewModel.CurrentLanguageName);
        Assert.False(viewModel.IsZhHansSelected);
        Assert.True(viewModel.IsEnglishSelected);
        Assert.Equal("Chinese Yuan", viewModel.Rows[0].DisplayName);
    }

    [Fact]
    public async Task SetLanguage_Updates_UI_Text_CheckMarks_And_Persists_The_Choice()
    {
        var harness = new Harness();
        var viewModel = await harness.CreateViewModelAsync(Harness.Saved("CNY", "USD") with { BaseCurrency = "CNY", BaseAmount = 1000m });
        Assert.Equal("1 CNY = 0.1429 USD", viewModel.Rows[1].RateText);

        viewModel.SetLanguageCommand.Execute("zh-Hans");

        Assert.Equal(AppLanguage.ZhHans, viewModel.Strings.Language);
        Assert.Equal("简体中文", viewModel.CurrentLanguageName);
        Assert.True(viewModel.IsZhHansSelected);
        Assert.False(viewModel.IsEnglishSelected);
        Assert.Equal("人民币", viewModel.Rows[0].DisplayName);
        Assert.Equal("美元", viewModel.Rows[1].DisplayName);
        Assert.StartsWith("更新于 ", viewModel.StatusText);
        Assert.Equal("zh-Hans", (await harness.ReadSavedStateAsync()).Language);

        viewModel.SetLanguageCommand.Execute("en");

        Assert.Equal(AppLanguage.English, viewModel.Strings.Language);
        Assert.Equal("English", viewModel.CurrentLanguageName);
        Assert.False(viewModel.IsZhHansSelected);
        Assert.True(viewModel.IsEnglishSelected);
        Assert.Equal("US Dollar", viewModel.Rows[1].DisplayName);
        Assert.StartsWith("Updated ", viewModel.StatusText);
        Assert.Equal("en", (await harness.ReadSavedStateAsync()).Language);
    }

    [Fact]
    public async Task SetLanguage_Does_Not_Overwrite_The_Text_Being_Edited()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Harness.Saved("CNY", "USD"));
        var dollar = viewModel.Rows[1];
        dollar.BeginEdit();
        dollar.AmountText = "12.3";

        viewModel.SetLanguageCommand.Execute("zh-Hans");

        Assert.True(dollar.IsEditing);
        Assert.True(dollar.IsBase);
        Assert.Equal("12.3", dollar.AmountText);
        Assert.Equal("1 USD = 7.000 CNY", viewModel.Rows[0].RateText);
    }

    [Fact]
    public async Task Async_Load_Applies_Saved_Language_And_Notifies_CurrentLanguageName()
    {
        var logger = new CollectingLogger([]);
        var inner = new InMemoryStateStore();
        var seedRepository = new StateRepository(inner, () => AppState.CreateDefault("USD"), logger);
        await seedRepository.SaveAsync(Harness.Saved("CNY", "USD") with { Language = "zh-Hans" }, CancellationToken.None);

        var repository = new StateRepository(new YieldingStateStore(inner), () => AppState.CreateDefault("USD"), logger);
        var rates = new ExchangeRateService(
            [new FakeRateProvider(ExchangeRateApiProvider.SourceId), new FakeRateProvider(CurrencyApiProvider.SourceId)],
            new MutableTimeProvider(TestSnapshots.Now),
            logger);
        var viewModel = new MainViewModel(
            rates,
            new AppStateService(repository, logger),
            new Localizer(AppLanguage.English),
            CultureInfo.GetCultureInfo("en-US"),
            logger);

        // 异步读档尚未完成时，窗口先按初始语言建立绑定
        Assert.False(viewModel.Initialization.IsCompleted);
        Assert.Equal("English", viewModel.CurrentLanguageName);

        var notifications = new List<string?>();
        viewModel.PropertyChanged += (_, e) => notifications.Add(e.PropertyName);

        await viewModel.Initialization;

        Assert.Contains(nameof(MainViewModel.CurrentLanguageName), notifications);
        Assert.Equal("简体中文", viewModel.CurrentLanguageName);
    }

    private sealed class YieldingStateStore(IAppStateStore inner) : IAppStateStore
    {
        public async Task<byte[]?> ReadAsync(CancellationToken cancellationToken)
        {
            await Task.Yield();
            return await inner.ReadAsync(cancellationToken);
        }

        public Task WriteAsync(byte[] bytes, CancellationToken cancellationToken) => inner.WriteAsync(bytes, cancellationToken);

        public Task BackupAsync(CancellationToken cancellationToken) => inner.BackupAsync(cancellationToken);
    }
}
