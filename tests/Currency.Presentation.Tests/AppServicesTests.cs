using System.Globalization;
using System.Net;
using Currency.Core.Logging;
using Currency.Core.State;
using Currency.Presentation;
using Currency.Presentation.Localization;
using Currency.Presentation.Tests.TestSupport;

namespace Currency.Presentation.Tests;

public class AppServicesTests
{
    [Fact]
    public async Task Create_Wires_A_Main_View_Model_That_Survives_Being_Offline()
    {
        var services = AppServices.Create(
            new InMemoryStateStore(),
            NullAppLogger.Instance,
            AppLanguage.English,
            CultureInfo.GetCultureInfo("en-US"),
            new MutableTimeProvider(TestSnapshots.Now),
            new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)));

        await services.MainViewModel.Initialization;

        Assert.Equal(5, services.MainViewModel.Rows.Count);   // USD、EUR、JPY、GBP、HKD
        Assert.NotNull(services.MainViewModel.ErrorBannerText);   // 两个来源都返回 404
        Assert.StartsWith("Currency/", services.UserAgent);
    }

    [Theory]
    [InlineData("zh-CN", "CNY")]
    [InlineData("en-US", "USD")]
    [InlineData("de-DE", "EUR")]
    [InlineData("en", null)]
    public void Resolves_The_System_Currency_From_The_Culture(string cultureName, string? expected)
    {
        Assert.Equal(expected, AppServices.GetSystemCurrencyCode(CultureInfo.GetCultureInfo(cultureName)));
    }
}
