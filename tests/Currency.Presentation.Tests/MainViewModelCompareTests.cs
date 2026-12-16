using Currency.Core.Currencies;
using Currency.Core.State;
using Currency.Presentation.Tests.TestSupport;

namespace Currency.Presentation.Tests;

public class MainViewModelCompareTests
{
    private static AppState SavedWithRates(params string[] codes) => new(codes, codes[0], 1m, TestSnapshots.Simple());

    [Fact]
    public async Task Compare_Mode_Converts_Each_Row_And_Marks_The_Cheapest()
    {
        var viewModel = await new Harness().CreateViewModelAsync(SavedWithRates("CNY", "USD", "JPY", "EUR"));
        viewModel.SetModeCommand.Execute("compare");

        Assert.True(viewModel.IsCompareMode);
        Assert.False(viewModel.IsBaseMode);
        Assert.True(viewModel.Rows[0].IsCompareTarget);
        Assert.Equal("Comparison target", viewModel.Rows[0].RateText);   // Harness 默认英文

        // 14 USD = 98 CNY；700 JPY = 49 CNY；7 EUR = 98 CNY
        viewModel.Rows[1].BeginEdit();
        viewModel.Rows[1].AmountText = "14";
        viewModel.Rows[1].EndEdit();

        viewModel.Rows[2].BeginEdit();
        viewModel.Rows[2].AmountText = "700";
        viewModel.Rows[2].EndEdit();

        viewModel.Rows[3].BeginEdit();
        viewModel.Rows[3].AmountText = "7";
        viewModel.Rows[3].EndEdit();

        Assert.Equal("1 USD = 7.000 CNY", viewModel.Rows[1].RateText);
        Assert.Equal("14.00", viewModel.Rows[1].AmountText);
        Assert.Equal("CN¥ 98.00", viewModel.Rows[1].ConvertedText);
        Assert.False(viewModel.Rows[1].IsCheapest);

        Assert.Equal("1 JPY = 0.07000 CNY", viewModel.Rows[2].RateText);
        Assert.Equal("700.0", viewModel.Rows[2].AmountText);
        Assert.Equal("CN¥ 49.00", viewModel.Rows[2].ConvertedText);
        Assert.True(viewModel.Rows[2].IsCheapest);

        Assert.Equal("CN¥ 98.00", viewModel.Rows[3].ConvertedText);
        Assert.False(viewModel.Rows[3].IsCheapest);
    }

    [Fact]
    public async Task Empty_Invalid_And_Missing_Rate_Rows_Show_Dash_And_Are_Not_Cheapest()
    {
        var viewModel = await new Harness().CreateViewModelAsync(SavedWithRates("CNY", "USD", "JPY", "GBP"));
        viewModel.SetCompareMode(true);

        Assert.Equal(string.Empty, viewModel.Rows[1].AmountText);
        Assert.Equal("—", viewModel.Rows[1].ConvertedText);
        Assert.DoesNotContain(viewModel.Rows, row => row.IsCheapest);

        viewModel.Rows[1].BeginEdit();
        viewModel.Rows[1].AmountText = "abc";
        viewModel.Rows[1].EndEdit();
        Assert.Equal("abc", viewModel.Rows[1].AmountText);
        Assert.Equal("—", viewModel.Rows[1].ConvertedText);

        viewModel.Rows[2].BeginEdit();
        viewModel.Rows[2].AmountText = "700";
        viewModel.Rows[2].EndEdit();
        viewModel.Rows[3].BeginEdit();   // GBP 不在快照中
        viewModel.Rows[3].AmountText = "1";
        viewModel.Rows[3].EndEdit();

        Assert.True(viewModel.Rows[2].IsCheapest);
        Assert.False(viewModel.Rows[3].IsCheapest);
        Assert.Equal("—", viewModel.Rows[3].ConvertedText);
    }

    [Fact]
    public async Task Switching_Modes_Preserves_Both_Sets_Of_Amounts()
    {
        var viewModel = await new Harness().CreateViewModelAsync(SavedWithRates("CNY", "USD"));
        viewModel.Rows[1].BeginEdit();
        viewModel.Rows[1].AmountText = "14";   // 等值模式：14 USD 成为基准
        viewModel.Rows[1].EndEdit();

        viewModel.SetCompareMode(true);
        viewModel.Rows[1].BeginEdit();
        viewModel.Rows[1].AmountText = "28";   // 比价模式：独立记录 28 USD
        viewModel.Rows[1].EndEdit();

        viewModel.SetCompareMode(false);
        Assert.Equal("USD", viewModel.Rows[1].Currency.Code);
        Assert.Equal("14.00", viewModel.Rows[1].AmountText);

        viewModel.SetCompareMode(true);
        Assert.Equal("28.00", viewModel.Rows[1].AmountText);
        Assert.Equal("CN¥ 196.00", viewModel.Rows[1].ConvertedText);
    }

    [Fact]
    public async Task Changing_Target_Keeps_Its_Position_And_Recomputes()
    {
        var viewModel = await new Harness().CreateViewModelAsync(SavedWithRates("CNY", "USD", "JPY"));
        viewModel.SetCompareMode(true);
        viewModel.Rows[1].BeginEdit();
        viewModel.Rows[1].AmountText = "100";
        viewModel.Rows[1].EndEdit();

        viewModel.SetCompareTargetCommand.Execute("JPY");

        Assert.Equal(["CNY", "USD", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));
        Assert.Equal("JPY", viewModel.CompareTargetCode);
        Assert.Equal("Japanese Yen", viewModel.CompareTargetName);
        Assert.False(viewModel.Rows[0].IsCompareTarget);
        Assert.True(viewModel.Rows[0].ShowAmountInput);
        Assert.True(viewModel.Rows[2].IsCompareTarget);
        Assert.False(viewModel.Rows[2].ShowAmountInput);
        Assert.Equal("1 USD = 100.00 JPY", viewModel.Rows[1].RateText);
        Assert.Equal("¥ 10,000", viewModel.Rows[1].ConvertedText);
        Assert.True(viewModel.Rows[1].IsCheapest);
    }

    [Fact]
    public async Task Removing_Target_Or_Cheapest_Row_Repairs_State()
    {
        var viewModel = await new Harness().CreateViewModelAsync(SavedWithRates("CNY", "USD", "JPY"));
        viewModel.SetCompareMode(true);
        viewModel.Rows[1].BeginEdit();
        viewModel.Rows[1].AmountText = "14";
        viewModel.Rows[1].EndEdit();
        viewModel.Rows[2].BeginEdit();
        viewModel.Rows[2].AmountText = "700";
        viewModel.Rows[2].EndEdit();

        viewModel.Rows[2].RemoveCommand.Execute(null);   // 删除最省的 JPY
        Assert.True(viewModel.Rows[1].IsCheapest);

        viewModel.Rows[0].RemoveCommand.Execute(null);   // 删除目标 CNY
        Assert.Equal("USD", viewModel.CompareTargetCode);
        Assert.False(viewModel.Rows[0].IsCheapest);      // 唯一非目标行自动成为目标
        Assert.True(viewModel.Rows[0].IsCompareTarget);
    }

    [Fact]
    public async Task Compare_Choices_Survive_A_Reload()
    {
        var harness = new Harness();
        var viewModel = await harness.CreateViewModelAsync(SavedWithRates("USD", "CNY", "JPY"));
        viewModel.SetCompareMode(true);
        viewModel.SetCompareTargetCommand.Execute("CNY");
        viewModel.Rows[0].BeginEdit();
        viewModel.Rows[0].AmountText = "14";
        viewModel.Rows[0].EndEdit();

        Assert.True(await viewModel.FlushOnExitAsync());
        var saved = await harness.ReadSavedStateAsync();
        Assert.Equal("compare", saved.Mode);
        Assert.Equal("CNY", saved.CompareTarget);
        Assert.Equal(14m, saved.CompareAmounts!["USD"]);

        var reloaded = await harness.CreateViewModelAsync(saved);
        Assert.True(reloaded.IsCompareMode);
        Assert.Equal("CNY", reloaded.CompareTargetCode);
        Assert.Equal(["USD", "CNY", "JPY"], reloaded.Rows.Select(row => row.Currency.Code));
        Assert.True(reloaded.Rows[1].IsCompareTarget);
        Assert.False(reloaded.Rows[1].ShowAmountInput);
        Assert.Equal("CN¥ 98.00", reloaded.Rows[0].ConvertedText);
        Assert.True(reloaded.Rows[0].IsCheapest);
    }

    [Fact]
    public async Task Removing_Default_Target_In_Base_Mode_Falls_Back_When_Entering_Compare_Mode()
    {
        var viewModel = await new Harness().CreateViewModelAsync(SavedWithRates("CNY", "USD"));

        viewModel.Rows[0].RemoveCommand.Execute(null);   // 等值模式删除默认目标 CNY
        viewModel.SetCompareMode(true);

        Assert.Equal("USD", viewModel.CompareTargetCode);
        Assert.Single(viewModel.Rows);
        Assert.True(viewModel.Rows[0].IsCompareTarget);
    }

    [Fact]
    public async Task Adding_First_Non_Cny_Currency_To_Empty_List_Becomes_Compare_Target()
    {
        var viewModel = await new Harness().CreateViewModelAsync(SavedWithRates("CNY"));
        viewModel.Rows[0].RemoveCommand.Execute(null);   // 清空列表

        viewModel.AddCurrency(CurrencyCatalog.Find("USD")!);
        viewModel.SetCompareMode(true);

        Assert.Equal("USD", viewModel.CompareTargetCode);
        Assert.Single(viewModel.Rows);
        Assert.True(viewModel.Rows[0].IsCompareTarget);
    }

    [Fact]
    public async Task Compare_Mode_Keeps_Order_And_Allows_Free_Move_Commands()
    {
        var viewModel = await new Harness().CreateViewModelAsync(SavedWithRates("USD", "JPY", "CNY", "EUR"));
        viewModel.SetCompareMode(true);

        Assert.Equal(["USD", "JPY", "CNY", "EUR"], viewModel.Rows.Select(row => row.Currency.Code));
        Assert.True(viewModel.Rows[2].IsCompareTarget);

        Assert.False(viewModel.Rows[0].CanMoveUp);
        Assert.True(viewModel.Rows[0].CanMoveDown);
        Assert.True(viewModel.Rows[1].CanMoveUp);
        Assert.True(viewModel.Rows[1].CanMoveDown);
        Assert.True(viewModel.Rows[2].CanMoveUp);
        Assert.True(viewModel.Rows[2].CanMoveDown);
        Assert.True(viewModel.Rows[3].CanMoveUp);
        Assert.False(viewModel.Rows[3].CanMoveDown);

        // 目标行可自由上移，且移动后仍是目标币种
        viewModel.Rows[2].MoveUpCommand.Execute(null);
        Assert.Equal(["USD", "CNY", "JPY", "EUR"], viewModel.Rows.Select(row => row.Currency.Code));
        Assert.True(viewModel.Rows[1].IsCompareTarget);
        Assert.False(viewModel.Rows[1].ShowAmountInput);

        // 普通行可移到目标行上方
        viewModel.Rows[2].MoveUpCommand.Execute(null);
        Assert.Equal(["USD", "JPY", "CNY", "EUR"], viewModel.Rows.Select(row => row.Currency.Code));
        viewModel.Rows[3].MoveUpCommand.Execute(null);
        Assert.Equal(["USD", "JPY", "EUR", "CNY"], viewModel.Rows.Select(row => row.Currency.Code));
        Assert.True(viewModel.Rows[3].IsCompareTarget);
    }

    [Fact]
    public async Task Compare_Mode_With_Non_First_Target_Preserves_Order_On_Add_Remove_And_Mode_Switch()
    {
        var viewModel = await new Harness().CreateViewModelAsync(SavedWithRates("USD", "JPY", "CNY", "EUR"));
        viewModel.SetCompareMode(true);

        viewModel.AddCurrency(CurrencyCatalog.Find("GBP")!);
        Assert.Equal(["USD", "JPY", "CNY", "EUR", "GBP"], viewModel.Rows.Select(row => row.Currency.Code));
        Assert.Equal("CNY", viewModel.CompareTargetCode);
        Assert.True(viewModel.Rows[2].IsCompareTarget);

        viewModel.Rows[1].RemoveCommand.Execute(null);   // 删除目标上方的普通行 JPY
        Assert.Equal(["USD", "CNY", "EUR", "GBP"], viewModel.Rows.Select(row => row.Currency.Code));
        Assert.Equal("CNY", viewModel.CompareTargetCode);
        Assert.True(viewModel.Rows[1].IsCompareTarget);

        viewModel.Rows[1].RemoveCommand.Execute(null);   // 删除非首位目标 CNY，回退到剩余首行 USD
        Assert.Equal(["USD", "EUR", "GBP"], viewModel.Rows.Select(row => row.Currency.Code));
        Assert.Equal("USD", viewModel.CompareTargetCode);
        Assert.True(viewModel.Rows[0].IsCompareTarget);

        viewModel.SetCompareMode(false);
        viewModel.SetCompareMode(true);
        Assert.Equal(["USD", "EUR", "GBP"], viewModel.Rows.Select(row => row.Currency.Code));
        Assert.Equal("USD", viewModel.CompareTargetCode);
        Assert.True(viewModel.Rows[0].IsCompareTarget);
    }

    [Fact]
    public async Task Base_Mode_Load_Add_And_Remove_Do_Not_Reorder_To_Compare_Target()
    {
        var viewModel = await new Harness().CreateViewModelAsync(SavedWithRates("USD", "JPY", "CNY", "EUR"));
        Assert.Equal(["USD", "JPY", "CNY", "EUR"], viewModel.Rows.Select(row => row.Currency.Code));

        viewModel.AddCurrency(CurrencyCatalog.Find("GBP")!);
        Assert.Equal(["USD", "JPY", "CNY", "EUR", "GBP"], viewModel.Rows.Select(row => row.Currency.Code));

        viewModel.Rows[4].RemoveCommand.Execute(null);
        Assert.Equal(["USD", "JPY", "CNY", "EUR"], viewModel.Rows.Select(row => row.Currency.Code));

        // 等值模式删除比价目标本身时只修复目标代码，不移动其他行；重新添加也不置顶
        viewModel.Rows[2].RemoveCommand.Execute(null);
        Assert.Equal("USD", viewModel.CompareTargetCode);
        Assert.Equal(["USD", "JPY", "EUR"], viewModel.Rows.Select(row => row.Currency.Code));

        viewModel.AddCurrency(CurrencyCatalog.Find("CNY")!);
        Assert.Equal(["USD", "JPY", "EUR", "CNY"], viewModel.Rows.Select(row => row.Currency.Code));
    }

    [Fact]
    public async Task Removing_Base_Currency_In_Compare_Mode_Resets_Base_Amount_To_One()
    {
        var viewModel = await new Harness().CreateViewModelAsync(SavedWithRates("CNY", "USD", "JPY"));
        viewModel.Rows[1].BeginEdit();
        viewModel.Rows[1].AmountText = "100";   // 等值模式基准为 100 USD
        viewModel.Rows[1].EndEdit();

        viewModel.SetCompareMode(true);
        viewModel.Rows[1].BeginEdit();
        viewModel.Rows[1].AmountText = "14";    // 比价模式 14 USD
        viewModel.Rows[1].EndEdit();
        viewModel.Rows[2].BeginEdit();
        viewModel.Rows[2].AmountText = "700";   // 比价模式 700 JPY，JPY 显示 "700.0"
        viewModel.Rows[2].EndEdit();

        // 在比价模式删除等值基准 USD：_baseAmount 应回退为 1m，而不是解析下一行 JPY 的比价显示值 700.0
        viewModel.Rows[1].RemoveCommand.Execute(null);
        Assert.Equal(["CNY", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));

        viewModel.SetCompareMode(false);
        Assert.Equal("JPY", viewModel.Rows.Single(row => row.IsBase).Currency.Code);
        Assert.Equal("1.000", viewModel.Rows[1].AmountText);   // JPY 成为等值基准，金额回退为 1
        Assert.Equal("0.07000", viewModel.Rows[0].AmountText); // CNY 按 1 JPY = 0.07 CNY 折算
    }
}
