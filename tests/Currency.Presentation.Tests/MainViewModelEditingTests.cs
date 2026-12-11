using Currency.Core.Currencies;
using Currency.Presentation.Tests.TestSupport;
using Currency.Presentation.ViewModels;

namespace Currency.Presentation.Tests;

public class MainViewModelEditingTests
{
    [Fact]
    public async Task Rows_Reflect_Saved_State_And_Render_From_The_Cached_Snapshot()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Harness.Saved("CNY", "USD", "EUR", "JPY", "GBP"));

        Assert.Equal(["CNY", "USD", "EUR", "JPY", "GBP"], viewModel.Rows.Select(row => row.Currency.Code));
        RowAssert.Matches(viewModel.Rows[0], "CNY", "1.000", isBase: true, rate: "");   // 1 要保留 4 位有效数字
        RowAssert.Matches(viewModel.Rows[1], "USD", "0.1429", isBase: false, rate: "1 CNY = 0.1429 USD");
        RowAssert.Matches(viewModel.Rows[2], "EUR", "0.07143", isBase: false, rate: "1 CNY = 0.07143 EUR");
        RowAssert.Matches(viewModel.Rows[3], "JPY", "14.29", isBase: false, rate: "1 CNY = 14.29 JPY");
        RowAssert.Matches(viewModel.Rows[4], "GBP", "—", isBase: false, rate: "");   // 快照里没有英镑
        Assert.True(viewModel.Rows[4].HasNoRate);
        Assert.False(viewModel.IsEmpty);
    }

    [Fact]
    public async Task Editing_A_Row_Makes_It_The_Base_And_Updates_The_Others()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Harness.Saved("CNY", "USD", "EUR", "JPY"));
        var dollar = viewModel.Rows[1];

        dollar.BeginEdit();
        dollar.AmountText = "14";

        RowAssert.Matches(dollar, "USD", "14", isBase: true, rate: "");            // 输入中的文本不被改写
        RowAssert.Matches(viewModel.Rows[0], "CNY", "98.00", isBase: false, rate: "1 USD = 7.000 CNY");
        RowAssert.Matches(viewModel.Rows[2], "EUR", "7.000", isBase: false, rate: "1 USD = 0.5000 EUR");
        RowAssert.Matches(viewModel.Rows[3], "JPY", "1,400", isBase: false, rate: "1 USD = 100.0 JPY");

        dollar.EndEdit();
        RowAssert.Matches(dollar, "USD", "14.00", isBase: true, rate: "");         // 失焦后补全格式
    }

    [Fact]
    public async Task Invalid_Input_Shows_Dashes_And_FullWidth_Input_Is_Accepted()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Harness.Saved("CNY", "USD"));
        var yuan = viewModel.Rows[0];

        yuan.BeginEdit();
        yuan.AmountText = "abc";

        RowAssert.Matches(yuan, "CNY", "abc", isBase: true, rate: "");
        RowAssert.Matches(viewModel.Rows[1], "USD", "—", isBase: false, rate: "1 CNY = 0.1429 USD");
        Assert.True(viewModel.Rows[1].IsPlaceholder);

        yuan.AmountText = "１２３．４５";                                           // 全角数字和全角句点
        RowAssert.Matches(viewModel.Rows[1], "USD", "17.64", isBase: false, rate: "1 CNY = 0.1429 USD");
    }

    [Fact]
    public async Task Add_Appends_And_Removing_The_Base_Hands_Over_To_The_Neighbor()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Harness.Saved("CNY", "USD"));

        viewModel.AddCurrency(CurrencyCatalog.Find("JPY")!);
        Assert.Equal(["CNY", "USD", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));
        RowAssert.Matches(viewModel.Rows[2], "JPY", "14.29", isBase: false, rate: "1 CNY = 14.29 JPY");

        viewModel.Rows[0].RemoveCommand.Execute(null);                          // 移除基准行 CNY

        Assert.Equal(["USD", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));
        RowAssert.Matches(viewModel.Rows[0], "USD", "0.1429", isBase: true, rate: "");   // 新基准沿用原来的显示值
        RowAssert.Matches(viewModel.Rows[1], "JPY", "14.29", isBase: false, rate: "1 USD = 100.0 JPY");

        viewModel.Rows[0].RemoveCommand.Execute(null);
        viewModel.Rows[0].RemoveCommand.Execute(null);
        Assert.True(viewModel.IsEmpty);
    }

    [Fact]
    public async Task Move_Up_And_Down_Respect_The_Bounds()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Harness.Saved("CNY", "USD", "EUR"));

        Assert.Equal([false, true, true], viewModel.Rows.Select(row => row.CanMoveUp));
        Assert.Equal([true, true, false], viewModel.Rows.Select(row => row.CanMoveDown));

        viewModel.Rows[1].MoveUpCommand.Execute(null);
        Assert.Equal(["USD", "CNY", "EUR"], viewModel.Rows.Select(row => row.Currency.Code));

        viewModel.Rows[0].MoveUpCommand.Execute(null);     // 已在首行
        Assert.Equal("USD", viewModel.Rows[0].Currency.Code);

        viewModel.Rows[2].MoveDownCommand.Execute(null);   // 已在末行
        Assert.Equal("EUR", viewModel.Rows[2].Currency.Code);

        viewModel.Rows[0].MoveDownCommand.Execute(null);
        Assert.Equal(["CNY", "USD", "EUR"], viewModel.Rows.Select(row => row.Currency.Code));
        Assert.True(viewModel.Rows[0].IsBase);                  // 排序不改变基准
    }

    [Fact]
    public async Task Changes_Are_Saved_And_Survive_A_Reload()
    {
        var harness = new Harness();
        var viewModel = await harness.CreateViewModelAsync(Harness.Saved("CNY", "USD", "EUR"));

        viewModel.Rows[1].BeginEdit();
        viewModel.Rows[1].AmountText = "14";
        viewModel.Rows[1].EndEdit();
        viewModel.Rows[2].MoveUpCommand.Execute(null);

        Assert.True(await viewModel.FlushOnExitAsync());
        var saved = await harness.ReadSavedStateAsync();
        Assert.Equal(["CNY", "EUR", "USD"], saved.Currencies);
        Assert.Equal("USD", saved.BaseCurrency);
        Assert.Equal(14m, saved.BaseAmount);
        Assert.NotNull(saved.CachedSnapshot);
    }

    [Fact]
    public async Task Damaged_State_File_Starts_From_Defaults_And_Notifies()
    {
        var harness = new Harness { Store = InMemoryStateStore.WithJson("{ broken") };

        var viewModel = await harness.CreateViewModelAsync();

        Assert.Equal(["USD", "EUR", "JPY", "GBP", "HKD"], viewModel.Rows.Select(row => row.Currency.Code));
        Assert.True(harness.Store.BackedUp);
        Assert.Equal(["The settings file was damaged. Defaults have been restored."], harness.Notifications.Messages);
    }
}
