using Currency.Core.Exchange;
using Currency.Core.State;
using Currency.Presentation.Tests.TestSupport;
using static Currency.Presentation.Tests.TestSupport.TestSnapshots;

namespace Currency.Presentation.Tests;

public class MainViewModelRefreshTests
{
    private static RateProviderException NetworkError(FakeRateProvider provider) =>
        new(provider.Id, RateProviderErrorKind.Network, "simulated");

    [Fact]
    public async Task First_Run_Refreshes_Automatically_And_Shows_An_Error_Banner_When_It_Fails()
    {
        var harness = new Harness();
        harness.Primary.EnqueueError(NetworkError(harness.Primary));
        harness.Fallback.EnqueueError(NetworkError(harness.Fallback));

        var viewModel = await harness.CreateViewModelAsync();        // 没有保存过状态

        Assert.Equal(["USD", "EUR", "JPY", "GBP", "HKD"], viewModel.Rows.Select(row => row.Currency.Code));
        RowAssert.Matches(viewModel.Rows[0], "USD", "1.000", isBase: true, rate: "");
        RowAssert.Matches(viewModel.Rows[1], "EUR", "—", isBase: false, rate: "");
        Assert.False(viewModel.IsRefreshing);
        Assert.Equal("No exchange rates yet", viewModel.StatusText);
        Assert.Null(viewModel.SourceLinkText);
        Assert.Null(viewModel.SourceUri);
        Assert.Equal("Unable to get exchange rates. Check your network connection.", viewModel.ErrorBannerText);
        Assert.Null(viewModel.WarningBannerText);
    }

    [Fact]
    public async Task Does_Not_Phone_Home_At_Startup_When_The_Cached_Data_Is_Fresh()
    {
        var harness = new Harness();

        await harness.CreateViewModelAsync(Harness.Saved("CNY", "USD"));

        Assert.Equal(0, harness.Primary.Calls);
        Assert.Equal(0, harness.Fallback.Calls);
    }

    [Fact]
    public async Task Refreshes_At_Startup_Once_The_Next_Update_Time_Has_Passed()
    {
        var harness = new Harness();
        harness.Primary.EnqueueSnapshot(Simple());
        var saved = Harness.Saved("CNY", "USD") with
        {
            CachedSnapshot = Simple() with { NextUpdateUtc = Now.AddMinutes(-1) },
        };

        await harness.CreateViewModelAsync(saved);

        Assert.Equal(1, harness.Primary.Calls);
    }

    [Fact]
    public async Task Manual_Refresh_Updates_Rows_The_Status_Bar_And_The_Source_Link()
    {
        var harness = new Harness();
        var viewModel = await harness.CreateViewModelAsync(Harness.Saved("CNY", "USD"));
        harness.Primary.EnqueueSnapshot(Simple() with
        {
            AsOfUtc = Now,
            NextUpdateUtc = Now.AddHours(24),
            Rates = new Dictionary<string, decimal>(StringComparer.Ordinal) { ["USD"] = 1m, ["CNY"] = 8m },
        });

        await viewModel.RefreshCommand.ExecuteAsync(null);

        Assert.False(viewModel.IsRefreshing);
        RowAssert.Matches(viewModel.Rows[1], "USD", "0.1250", isBase: false, rate: "1 CNY = 0.1250 USD");
        Assert.StartsWith("Updated ", viewModel.StatusText);
        Assert.Equal("Rates By Exchange Rate API", viewModel.SourceLinkText);
        Assert.Equal("https://www.exchangerate-api.com/", viewModel.SourceUri!.ToString());
        Assert.Null(viewModel.ErrorBannerText);
    }

    [Fact]
    public async Task Refresh_Within_The_Cooldown_Does_Not_Call_Any_Source()
    {
        var harness = new Harness();
        var viewModel = await harness.CreateViewModelAsync(Harness.Saved("CNY", "USD"));
        // 第一次刷新拿到更新的数据，不触发「已是最新数据」的提示
        harness.Primary.EnqueueSnapshot(Simple() with { AsOfUtc = Now, NextUpdateUtc = Now.AddHours(24) });

        await viewModel.RefreshCommand.ExecuteAsync(null);
        await viewModel.RefreshCommand.ExecuteAsync(null);           // 距上次成功不足 10 秒

        Assert.Equal(1, harness.Primary.Calls);
        Assert.Equal(["Already up to date"], harness.Notifications.Messages);
    }

    [Fact]
    public async Task Failed_Refresh_Keeps_Old_Data_And_Shows_A_Retry_Banner_Until_It_Succeeds()
    {
        var harness = new Harness();
        var viewModel = await harness.CreateViewModelAsync(Harness.Saved("CNY", "USD"));
        harness.Primary.EnqueueError(new RateProviderException(harness.Primary.Id, RateProviderErrorKind.InvalidResponse, "bad"));
        harness.Fallback.EnqueueError(NetworkError(harness.Fallback));

        await viewModel.RefreshCommand.ExecuteAsync(null);

        RowAssert.Matches(viewModel.Rows[1], "USD", "0.1429", isBase: false, rate: "1 CNY = 0.1429 USD");   // 旧数据原样保留
        Assert.Equal("Unable to get exchange rates. Check your network connection.", viewModel.ErrorBannerText);
        Assert.Contains(harness.Log, line => line.StartsWith("WRN") && line.Contains("exchange-rate-api-open"));

        harness.Primary.EnqueueError(NetworkError(harness.Primary));
        harness.Fallback.EnqueueSnapshot(Simple() with { SourceId = CurrencyApiProvider.SourceId, NextUpdateUtc = null });
        await viewModel.RefreshCommand.ExecuteAsync(null);                                          // 失败后重试不受冷却限制

        Assert.Null(viewModel.ErrorBannerText);
        Assert.Equal("currency-api", viewModel.SourceLinkText);
        Assert.Equal("https://github.com/fawazahmed0/exchange-api", viewModel.SourceUri!.ToString());
    }

    [Fact]
    public async Task A_429_From_Every_Source_Is_Explained_To_The_User()
    {
        var harness = new Harness();
        harness.Primary.EnqueueError(new RateProviderException(harness.Primary.Id, RateProviderErrorKind.RateLimited, "HTTP 429"));
        harness.Fallback.EnqueueError(new RateProviderException(harness.Fallback.Id, RateProviderErrorKind.RateLimited, "HTTP 429"));

        var viewModel = await harness.CreateViewModelAsync();

        Assert.Equal("Unable to get exchange rates. Too many requests. Try again in 20 minutes.", viewModel.ErrorBannerText);
    }

    [Fact]
    public async Task Stale_Data_Shows_A_Warning_Banner()
    {
        var harness = new Harness();
        var stale = Simple(withNextUpdate: false) with { AsOfUtc = Now.AddHours(-25), FetchedUtc = Now.AddMinutes(-10) };

        var viewModel = await harness.CreateViewModelAsync(new AppState(["USD"], "USD", 1m, stale));

        Assert.Equal(0, harness.Primary.Calls);                      // 不满足自动刷新条件
        Assert.StartsWith("Data may be out of date (updated ", viewModel.WarningBannerText!);
        Assert.Null(viewModel.ErrorBannerText);
        Assert.Null(viewModel.InfoBannerText);
    }

    [Fact]
    public async Task Announces_When_The_Primary_Source_Will_Stop_Working()
    {
        var harness = new Harness();
        var snapshot = Simple() with { EolUtc = Now.AddDays(30) };

        var viewModel = await harness.CreateViewModelAsync(new AppState(["USD"], "USD", 1m, snapshot));

        Assert.StartsWith("This data source will stop working on ", viewModel.InfoBannerText!);
        Assert.Null(viewModel.WarningBannerText);
    }

    [Fact]
    public async Task Opening_The_Add_Dialog_Raises_An_Event()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Harness.Saved("CNY"));
        var raised = 0;
        viewModel.AddCurrencyRequested += (_, _) => raised++;

        viewModel.OpenAddDialogCommand.Execute(null);

        Assert.Equal(1, raised);
    }
}
