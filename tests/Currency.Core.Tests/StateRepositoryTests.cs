using System.Text;
using Currency.Core.Exchange;
using Currency.Core.Logging;
using Currency.Core.State;
using Currency.Core.Tests.TestSupport;

namespace Currency.Core.Tests;

public class StateRepositoryTests
{
    private static readonly DateTimeOffset AsOf = new(2026, 12, 10, 0, 2, 32, TimeSpan.Zero);

    private static StateRepository CreateRepository(InMemoryStateStore store, string systemCurrency = "USD") =>
        new(store, () => AppState.CreateDefault(systemCurrency), NullAppLogger.Instance);

    private static RateSnapshot SimpleSnapshot() => new(
        "exchange-rate-api-open", "USD", AsOf, AsOf.AddHours(24), null, AsOf.AddMinutes(1),
        new Dictionary<string, decimal>(StringComparer.Ordinal) { ["USD"] = 1m, ["CNY"] = 7m });

    [Fact]
    public async Task Missing_File_Gives_Defaults_Without_Reset()
    {
        var result = await CreateRepository(new InMemoryStateStore()).LoadAsync(CancellationToken.None);

        Assert.False(result.WasReset);
        Assert.Equal(["USD", "EUR", "JPY", "GBP", "HKD"], result.State.Currencies);
        Assert.Equal("USD", result.State.BaseCurrency);
        Assert.Equal(1m, result.State.BaseAmount);
        Assert.Null(result.State.CachedSnapshot);
    }

    [Fact]
    public async Task Default_List_Puts_The_System_Currency_First()
    {
        var result = await CreateRepository(new InMemoryStateStore(), "CNY").LoadAsync(CancellationToken.None);

        Assert.Equal(["CNY", "USD", "EUR", "JPY", "GBP", "HKD"], result.State.Currencies);
        Assert.Equal("CNY", result.State.BaseCurrency);
    }

    [Fact]
    public async Task Save_Then_Load_Round_Trips_Everything()
    {
        var store = new InMemoryStateStore();
        var repository = CreateRepository(store);
        await repository.SaveAsync(
            new AppState(["JPY", "CNY"], "JPY", 1234.5678m, SimpleSnapshot()),
            CancellationToken.None);

        var json = Encoding.UTF8.GetString(store.Data!);
        Assert.Contains("\"schemaVersion\": 1", json);
        Assert.Contains("\"baseAmount\": \"1234.5678\"", json);   // 十进制数用字符串保存
        Assert.Contains("\"CNY\": \"7\"", json);

        var loaded = await repository.LoadAsync(CancellationToken.None);

        Assert.False(loaded.WasReset);
        Assert.Equal(["JPY", "CNY"], loaded.State.Currencies);
        Assert.Equal("JPY", loaded.State.BaseCurrency);
        Assert.Equal(1234.5678m, loaded.State.BaseAmount);
        var snapshot = Assert.IsType<RateSnapshot>(loaded.State.CachedSnapshot);
        Assert.Equal(SimpleSnapshot().SourceId, snapshot.SourceId);
        Assert.Equal(SimpleSnapshot().AsOfUtc, snapshot.AsOfUtc);
        Assert.Equal(SimpleSnapshot().NextUpdateUtc, snapshot.NextUpdateUtc);
        Assert.Equal(SimpleSnapshot().FetchedUtc, snapshot.FetchedUtc);
        Assert.Equal(SimpleSnapshot().Rates, snapshot.Rates);
    }

    [Fact]
    public async Task Corrupt_File_Is_Backed_Up_And_Gives_Defaults()
    {
        var store = InMemoryStateStore.WithJson("{ this is not json");

        var result = await CreateRepository(store).LoadAsync(CancellationToken.None);

        Assert.True(result.WasReset);
        Assert.True(store.BackedUp);
        Assert.Equal(5, result.State.Currencies.Count);   // 系统货币是 USD，去重后是 USD、EUR、JPY、GBP、HKD
    }

    [Fact]
    public async Task Newer_Schema_Version_Is_Treated_As_Unreadable()
    {
        var store = InMemoryStateStore.WithJson("""{"schemaVersion":99,"currencies":["CNY"]}""");

        var result = await CreateRepository(store).LoadAsync(CancellationToken.None);

        Assert.True(result.WasReset);
        Assert.True(store.BackedUp);
    }

    [Fact]
    public async Task Load_Drops_Unknown_Codes_And_Repairs_The_Base()
    {
        var store = InMemoryStateStore.WithJson(
            """{"schemaVersion":1,"currencies":["ZZZ","USD","EUR","USD"],"baseCurrency":"CHF","baseAmount":"12.5"}""");

        var result = await CreateRepository(store).LoadAsync(CancellationToken.None);

        Assert.Equal(["USD", "EUR"], result.State.Currencies);   // 目录外的代码丢弃，重复的去掉
        Assert.Equal("USD", result.State.BaseCurrency);          // 基准不在列表里，取第一项
        Assert.Equal(12.5m, result.State.BaseAmount);
        Assert.False(result.WasReset);
    }

    [Fact]
    public async Task Empty_List_Is_A_Legal_State()
    {
        var store = InMemoryStateStore.WithJson(
            """{"schemaVersion":1,"currencies":[],"baseCurrency":null,"baseAmount":null}""");

        var result = await CreateRepository(store).LoadAsync(CancellationToken.None);

        Assert.Empty(result.State.Currencies);
        Assert.Null(result.State.BaseCurrency);
        Assert.False(result.WasReset);
    }

    [Fact]
    public async Task Invalid_Cached_Snapshot_Is_Discarded()
    {
        var store = InMemoryStateStore.WithJson(
            """{"schemaVersion":1,"currencies":["USD"],"baseCurrency":"USD","baseAmount":"1","ratesCache":{"sourceId":"exchange-rate-api-open","baseCurrency":"USD","asOfUtc":"2026-12-10T00:02:32.0000000+00:00","fetchedUtc":"2026-12-10T08:30:00.0000000+00:00","rates":{"USD":"1","CNY":"-7"}}}""");

        var result = await CreateRepository(store).LoadAsync(CancellationToken.None);

        Assert.Null(result.State.CachedSnapshot);   // 非正汇率使整个快照无效
        Assert.False(result.WasReset);
    }

    [Fact]
    public async Task Saved_Language_Round_Trips()
    {
        var store = new InMemoryStateStore();
        var repository = CreateRepository(store);
        await repository.SaveAsync(
            new AppState(["CNY", "USD"], "CNY", 100m, null, "en"),
            CancellationToken.None);

        var json = Encoding.UTF8.GetString(store.Data!);
        Assert.Contains("\"language\": \"en\"", json);

        var loaded = await repository.LoadAsync(CancellationToken.None);
        Assert.Equal("en", loaded.State.Language);
    }

    [Fact]
    public async Task Missing_Language_Defaults_To_Null_For_Backward_Compatibility()
    {
        var store = InMemoryStateStore.WithJson(
            """{"schemaVersion":1,"currencies":["USD","EUR"],"baseCurrency":"USD","baseAmount":"1"}""");

        var result = await CreateRepository(store).LoadAsync(CancellationToken.None);

        Assert.False(result.WasReset);
        Assert.Null(result.State.Language);
    }

    [Theory]
    [InlineData("fr")]
    [InlineData("ZH-HANS")]
    [InlineData("")]
    public async Task Unknown_Language_Is_Normalized_To_Null(string stored)
    {
        var store = InMemoryStateStore.WithJson(
            $$"""{"schemaVersion":1,"currencies":["USD"],"baseCurrency":"USD","baseAmount":"1","language":"{{stored}}"}""");

        var result = await CreateRepository(store).LoadAsync(CancellationToken.None);

        Assert.Null(result.State.Language);
        Assert.False(result.WasReset);
    }

    [Fact]
    public async Task Compare_Mode_Settings_Round_Trip()
    {
        var store = new InMemoryStateStore();
        var repository = CreateRepository(store);
        var amounts = new Dictionary<string, decimal>(StringComparer.Ordinal)
        {
            ["USD"] = 100m,
            ["JPY"] = 15000m,
        };

        await repository.SaveAsync(
            new AppState(["CNY", "USD", "JPY"], "CNY", 1m, SimpleSnapshot(),
                Mode: "compare", CompareTarget: "CNY", CompareAmounts: amounts),
            CancellationToken.None);

        var json = Encoding.UTF8.GetString(store.Data!);
        Assert.Contains("\"schemaVersion\": 1", json);
        Assert.Contains("\"mode\": \"compare\"", json);
        Assert.Contains("\"compareTarget\": \"CNY\"", json);
        Assert.Contains("\"USD\": \"100\"", json);

        var loaded = await repository.LoadAsync(CancellationToken.None);
        Assert.False(loaded.WasReset);
        Assert.Equal("compare", loaded.State.Mode);
        Assert.Equal("CNY", loaded.State.CompareTarget);
        Assert.NotNull(loaded.State.CompareAmounts);
        Assert.Equal(100m, loaded.State.CompareAmounts!["USD"]);
        Assert.Equal(15000m, loaded.State.CompareAmounts!["JPY"]);
    }

    [Fact]
    public async Task Legacy_And_Invalid_Compare_Fields_Are_Repaired()
    {
        // 旧文件没有新字段：默认等值换算，目标优先 CNY，没有 CNY 时取首行
        var legacy = InMemoryStateStore.WithJson(
            """{"schemaVersion":1,"currencies":["USD","JPY"],"baseCurrency":"USD","baseAmount":"1"}""");
        var legacyState = (await CreateRepository(legacy).LoadAsync(CancellationToken.None)).State;
        Assert.Null(legacyState.Mode);
        Assert.Equal("USD", legacyState.CompareTarget);
        Assert.Null(legacyState.CompareAmounts);

        var withCny = InMemoryStateStore.WithJson(
            """{"schemaVersion":1,"currencies":["USD","CNY"],"mode":"invalid","compareTarget":"ZZZ","compareAmounts":{"USD":"-5","JPY":"10","CNY":"abc"}}""");
        var repaired = (await CreateRepository(withCny).LoadAsync(CancellationToken.None)).State;
        Assert.Null(repaired.Mode);
        Assert.Equal("CNY", repaired.CompareTarget);
        Assert.NotNull(repaired.CompareAmounts);
        Assert.Empty(repaired.CompareAmounts!);
    }
}
