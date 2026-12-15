using Currency.Core.State;
using Currency.Presentation.Tests.TestSupport;

namespace Currency.Presentation.Tests;

public class MainViewModelDragTests
{
    private static AppState Saved(params string[] codes) => new(codes, codes[0], 1m, TestSnapshots.Simple());

    [Fact]
    public async Task Move_Row_To_Insertion_Point_Reorders_And_Persists()
    {
        var harness = new Harness();
        var viewModel = await harness.CreateViewModelAsync(Saved("USD", "JPY", "CNY", "EUR"));

        var jpy = viewModel.Rows.Single(row => row.Currency.Code == "JPY");
        viewModel.MoveRowTo(jpy, insertionIndex: 3);   // 插到 CNY 之前：k=3 > oldIndex=1 → newIndex=2
        Assert.Equal(["USD", "CNY", "JPY", "EUR"], viewModel.Rows.Select(row => row.Currency.Code));

        var eur = viewModel.Rows.Single(row => row.Currency.Code == "EUR");
        viewModel.MoveRowTo(eur, insertionIndex: 0);   // 前插到头
        Assert.Equal(["EUR", "USD", "CNY", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));

        Assert.True(await viewModel.FlushOnExitAsync());
        var saved = await harness.ReadSavedStateAsync();
        Assert.Equal(["EUR", "USD", "CNY", "JPY"], saved.Currencies);   // 顺序已落盘
    }

    [Fact]
    public async Task No_Op_Insertion_Does_Not_Move_Or_Save()
    {
        var harness = new Harness();
        var viewModel = await harness.CreateViewModelAsync(Saved("USD", "JPY", "CNY"));
        var jpy = viewModel.Rows[1];

        viewModel.MoveRowTo(jpy, 1);   // 自己上缘
        viewModel.MoveRowTo(jpy, 2);   // 自己下缘
        Assert.Equal(["USD", "JPY", "CNY"], viewModel.Rows.Select(row => row.Currency.Code));

        Assert.True(await viewModel.FlushOnExitAsync());
        var saved = await harness.ReadSavedStateAsync();
        Assert.Equal(["USD", "JPY", "CNY"], saved.Currencies);   // 原地放回没有产生新的保存
    }

    [Theory]
    [InlineData(0, 0)]   // 负向越界钳到 0：末行移到顶部
    [InlineData(5, 2)]   // 正向越界钳到 Count：原地放回
    public async Task Out_Of_Range_Insertion_Index_Is_Clamped_Into_Range(int insertionIndex, int expectedIndex)
    {
        var viewModel = await new Harness().CreateViewModelAsync(Saved("USD", "JPY", "CNY"));
        var cny = viewModel.Rows[2];

        viewModel.MoveRowTo(cny, insertionIndex);
        Assert.Equal(expectedIndex, viewModel.Rows.IndexOf(cny));
    }

    [Fact]
    public async Task Compare_Mode_Clamps_Insertion_Below_The_Target_Row()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Saved("USD", "JPY", "CNY", "EUR"));
        viewModel.SetCompareMode(true);
        Assert.Equal(["CNY", "USD", "JPY", "EUR"], viewModel.Rows.Select(row => row.Currency.Code));   // 目标已置顶

        var eur = viewModel.Rows.Single(row => row.Currency.Code == "EUR");
        viewModel.MoveRowTo(eur, 0);   // 想拖到目标上方 → 钳到 k=1，落在目标正下方
        Assert.Equal(["CNY", "EUR", "USD", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));

        var target = viewModel.Rows[0];
        viewModel.MoveRowTo(target, 2);   // 拖目标行本身：整体忽略
        Assert.Equal(["CNY", "EUR", "USD", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));
        Assert.True(viewModel.Rows[0].IsCompareTarget);
    }

    [Fact]
    public async Task Menu_Move_Commands_Keep_Working_Alongside_MoveRowTo()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Saved("USD", "JPY", "CNY"));
        viewModel.SetCompareMode(true);
        Assert.Equal(["CNY", "USD", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));

        viewModel.Rows[1].MoveUpCommand.Execute(null);
        Assert.Equal(["CNY", "USD", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));   // 紧邻目标不可上移

        viewModel.Rows[2].MoveUpCommand.Execute(null);
        Assert.Equal(["CNY", "JPY", "USD"], viewModel.Rows.Select(row => row.Currency.Code));   // 其余行仍可上移

        viewModel.Rows[1].MoveUpCommand.Execute(null);
        Assert.Equal(["CNY", "JPY", "USD"], viewModel.Rows.Select(row => row.Currency.Code));   // JPY 现在紧邻目标，不可再上移
    }
}
