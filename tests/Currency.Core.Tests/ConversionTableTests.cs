using Currency.Core.Conversion;
using Currency.Core.Exchange;

namespace Currency.Core.Tests;

public class ConversionTableTests
{
    private static readonly DateTimeOffset AsOf = new(2026, 12, 10, 0, 2, 32, TimeSpan.Zero);

    private static RateSnapshot SimpleSnapshot() => new(
        "exchange-rate-api-open", "USD", AsOf, AsOf.AddHours(24), null, AsOf.AddMinutes(1),
        new Dictionary<string, decimal>(StringComparer.Ordinal) { ["USD"] = 1m, ["CNY"] = 7m, ["JPY"] = 100m });

    [Fact]
    public void Factors_Are_Relative_To_The_Requested_Base()
    {
        Assert.True(ConversionTable.TryCreate(SimpleSnapshot(), "CNY", out var table));

        Assert.Equal("CNY", table!.BaseCurrency);
        Assert.Equal(1m, table["CNY"]);
        Assert.Equal(1m / 7m, table["USD"]);
        Assert.Equal(100m / 7m, table["JPY"]);
        Assert.False(table.Contains("EUR"));
    }

    [Fact]
    public void Base_Currency_Missing_From_Snapshot_Fails()
    {
        Assert.False(ConversionTable.TryCreate(SimpleSnapshot(), "EUR", out var table));
        Assert.Null(table);
        Assert.False(ConversionTable.TryCreate(null, "USD", out _));
    }

    [Fact]
    public void Amounts_Round_Trip_Through_Two_Tables()
    {
        ConversionTable.TryCreate(SimpleSnapshot(), "CNY", out var fromCny);
        ConversionTable.TryCreate(SimpleSnapshot(), "USD", out var fromUsd);

        // 98 元按系数换成美元，再把美元换回元，回到原值
        Assert.Equal(14m, decimal.Round(98m * fromCny!["USD"], 20));
        Assert.Equal(98m, 14m * fromUsd!["CNY"]);
    }

    [Fact]
    public void Snapshot_Requires_Base_Two_Entries_And_Positive_Rates()
    {
        Assert.True(SimpleSnapshot().IsValid);

        var withoutBase = SimpleSnapshot() with { BaseCurrency = "EUR" };
        Assert.False(withoutBase.IsValid);

        var single = SimpleSnapshot() with { Rates = new Dictionary<string, decimal> { ["USD"] = 1m } };
        Assert.False(single.IsValid);

        var negative = SimpleSnapshot() with
        {
            Rates = new Dictionary<string, decimal> { ["USD"] = 1m, ["CNY"] = -7m },
        };
        Assert.False(negative.IsValid);
    }
}
