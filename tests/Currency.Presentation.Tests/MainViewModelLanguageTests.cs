using Currency.Presentation.Localization;
using Currency.Presentation.Tests.TestSupport;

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
        Assert.Equal("EN", viewModel.LanguageToggleText);
        Assert.StartsWith("更新于 ", viewModel.StatusText);
    }

    [Fact]
    public async Task Startup_Without_Saved_Language_Keeps_The_Initial_Language()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Harness.Saved("CNY", "USD"));

        Assert.Equal(AppLanguage.English, viewModel.Strings.Language);
        Assert.Equal("中", viewModel.LanguageToggleText);
        Assert.Equal("Chinese Yuan", viewModel.Rows[0].DisplayName);
    }

    [Fact]
    public async Task ToggleLanguage_Updates_UI_Text_And_Persists_The_Choice()
    {
        var harness = new Harness();
        var viewModel = await harness.CreateViewModelAsync(Harness.Saved("CNY", "USD") with { BaseCurrency = "CNY", BaseAmount = 1000m });
        Assert.Equal("1 CNY = 0.1429 USD", viewModel.Rows[1].RateText);

        viewModel.ToggleLanguageCommand.Execute(null);

        Assert.Equal(AppLanguage.ZhHans, viewModel.Strings.Language);
        Assert.Equal("EN", viewModel.LanguageToggleText);
        Assert.Equal("人民币", viewModel.Rows[0].DisplayName);
        Assert.Equal("美元", viewModel.Rows[1].DisplayName);
        Assert.StartsWith("更新于 ", viewModel.StatusText);
        Assert.Equal("zh-Hans", (await harness.ReadSavedStateAsync()).Language);

        viewModel.ToggleLanguageCommand.Execute(null);

        Assert.Equal(AppLanguage.English, viewModel.Strings.Language);
        Assert.Equal("中", viewModel.LanguageToggleText);
        Assert.Equal("US Dollar", viewModel.Rows[1].DisplayName);
        Assert.StartsWith("Updated ", viewModel.StatusText);
        Assert.Equal("en", (await harness.ReadSavedStateAsync()).Language);
    }

    [Fact]
    public async Task ToggleLanguage_Does_Not_Overwrite_The_Text_Being_Edited()
    {
        var viewModel = await new Harness().CreateViewModelAsync(Harness.Saved("CNY", "USD"));
        var dollar = viewModel.Rows[1];
        dollar.BeginEdit();
        dollar.AmountText = "12.3";

        viewModel.ToggleLanguageCommand.Execute(null);

        Assert.True(dollar.IsEditing);
        Assert.True(dollar.IsBase);
        Assert.Equal("12.3", dollar.AmountText);
        Assert.Equal("1 USD = 7.000 CNY", viewModel.Rows[0].RateText);
    }
}
