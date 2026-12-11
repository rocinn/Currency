using Currency.Presentation.ViewModels;

namespace Currency.Presentation.Tests.TestSupport;

internal static class RowAssert
{
    public static void Matches(CurrencyRowViewModel row, string code, string amount, bool isBase, string rate)
    {
        Assert.Equal(code, row.Currency.Code);
        Assert.Equal(amount, row.AmountText);
        Assert.Equal(isBase, row.IsBase);
        Assert.Equal(rate, row.RateText);
    }
}
