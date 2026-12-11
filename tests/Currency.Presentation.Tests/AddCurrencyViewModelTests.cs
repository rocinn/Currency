using Currency.Core.Currencies;
using Currency.Presentation.Localization;
using Currency.Presentation.Tests.TestSupport;
using Currency.Presentation.ViewModels;

namespace Currency.Presentation.Tests;

public class AddCurrencyViewModelTests
{
    private static AddCurrencyViewModel Create(IEnumerable<string> added, IReadOnlySet<string>? rated = null) =>
        new(new Localizer(AppLanguage.English), added, rated);

    [Fact]
    public void Filters_And_Ranks_As_The_User_Types()
    {
        var viewModel = Create(["USD"]);

        Assert.Equal(155, viewModel.Results.Count);
        Assert.Equal("AED", viewModel.SelectedItem!.Code);

        viewModel.Query = "ry";
        Assert.Equal("JPY", viewModel.Results[0].Code);

        viewModel.Query = "zzzz-no-such-currency";
        Assert.True(viewModel.IsEmpty);
        Assert.Null(viewModel.SelectedItem);
    }

    [Fact]
    public void Added_Currencies_Are_Marked_And_Not_Selectable()
    {
        var viewModel = Create(["USD", "JPY"]);
        viewModel.Query = "ye";

        var yen = Assert.Single(viewModel.Results, item => item.Code == "JPY");
        Assert.True(yen.IsAdded);
        Assert.False(yen.IsSelectable);
        Assert.Equal(0.45, yen.SelectionOpacity);
        Assert.Equal("Added", yen.AddedText);
        Assert.Equal("日元", yen.SecondaryName);      // 英文界面里显示中文名帮助辨认
    }

    [Fact]
    public void Currencies_Without_A_Rate_Are_Not_Selectable()
    {
        var rated = new HashSet<string>(StringComparer.Ordinal) { "USD", "CNY" };

        var viewModel = Create([], rated);
        viewModel.Query = "eur";

        var euro = Assert.Single(viewModel.Results);
        Assert.True(euro.HasNoRate);
        Assert.Equal("No rate", euro.NoRateText);
        Assert.False(euro.IsSelectable);
        Assert.Null(viewModel.SelectedItem);
    }

    [Fact]
    public void Enter_Adds_The_Selection_And_Moves_On()
    {
        var picked = new List<string>();
        var viewModel = Create(["USD"]);
        viewModel.Query = "j";
        viewModel.CurrencyPicked += (_, currency) => picked.Add(currency.Code);

        Assert.Equal("JMD", viewModel.SelectedItem!.Code);

        viewModel.MoveSelection(1);
        Assert.Equal("JOD", viewModel.SelectedItem!.Code);

        viewModel.AddSelectedCommand.Execute(null);
        Assert.Equal(["JOD"], picked);
        Assert.Equal("JPY", viewModel.SelectedItem!.Code);          // 接着选中下一个

        viewModel.Query = "jo";
        Assert.True(Assert.Single(viewModel.Results).IsAdded);      // 改了查询仍然标记为已添加
        Assert.False(viewModel.AddSelectedCommand.CanExecute(null));

        var closed = 0;
        viewModel.CloseRequested += (_, _) => closed++;
        viewModel.RequestClose();
        Assert.Equal(1, closed);
    }

    [Fact]
    public void Language_Change_Rebuilds_Items_And_Keeps_Selection_Until_Disposed()
    {
        var localizer = new Localizer(AppLanguage.English);
        var viewModel = new AddCurrencyViewModel(localizer, [], rated: null)
        {
            Query = "jpy",
        };
        viewModel.SelectedItem = viewModel.Results.Single(item => item.Code == "JPY");

        var englishYen = viewModel.SelectedItem;
        Assert.Equal("Japanese Yen", englishYen.Name);
        Assert.Equal("日元", englishYen.SecondaryName);
        Assert.Equal("Added", englishYen.AddedText);
        Assert.Equal("No rate", englishYen.NoRateText);

        localizer.SetLanguage(AppLanguage.ZhHans);

        var chineseYen = viewModel.SelectedItem;
        Assert.NotNull(chineseYen);
        Assert.NotSame(englishYen, chineseYen);
        Assert.Equal("JPY", chineseYen.Currency.Code);
        Assert.Equal("日元", chineseYen.Name);
        Assert.Equal("Japanese Yen", chineseYen.SecondaryName);
        Assert.Equal("已添加", chineseYen.AddedText);
        Assert.Equal("暂无汇率", chineseYen.NoRateText);

        viewModel.Dispose();
        localizer.SetLanguage(AppLanguage.English);

        Assert.Same(chineseYen, viewModel.SelectedItem);
        Assert.Equal("日元", viewModel.SelectedItem!.Name);
    }

    [Fact]
    public async Task Main_View_Model_Hands_Its_Added_Currencies_To_The_Dialog_And_Appends_Picks()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Harness.Saved("CNY", "USD"));
        var dialog = viewModel.CreateAddCurrencyViewModel();

        dialog.Query = "usd";
        Assert.True(Assert.Single(dialog.Results).IsAdded);

        dialog.Query = "gbp";
        Assert.True(Assert.Single(dialog.Results).HasNoRate);      // 快照里没有英镑

        dialog.Query = "jp";
        dialog.AddSelectedCommand.Execute(null);

        Assert.Equal(["CNY", "USD", "JPY"], viewModel.Rows.Select(row => row.Currency.Code));
    }
}
