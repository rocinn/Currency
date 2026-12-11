using System.Globalization;
using System.Net.Http;
using Currency.Core.Exchange;
using Currency.Core.Logging;
using Currency.Core.State;
using Currency.Presentation.Localization;
using Currency.Presentation.Services;
using Currency.Presentation.ViewModels;

namespace Currency.Presentation;

/// <summary>唯一的组装点，手写，不依赖任何容器。</summary>
public sealed class AppServices
{
    private AppServices(MainViewModel mainViewModel, string userAgent)
    {
        MainViewModel = mainViewModel;
        UserAgent = userAgent;
    }

    public MainViewModel MainViewModel { get; }

    public string UserAgent { get; }

    /// <param name="culture">系统文化，用来决定数字格式和默认基准货币。</param>
    /// <param name="timeProvider">测试时注入假时钟。</param>
    /// <param name="handler">测试时注入假的 HTTP 处理器。</param>
    public static AppServices Create(
        IAppStateStore store,
        IAppLogger logger,
        AppLanguage language,
        CultureInfo culture,
        TimeProvider? timeProvider = null,
        HttpMessageHandler? handler = null)
    {
        var time = timeProvider ?? TimeProvider.System;
        var http = new HttpClient(handler ?? new SocketsHttpHandler(), disposeHandler: false)
        {
            // 超时由刷新流程用 15 秒的取消令牌控制，这里不设 HttpClient.Timeout
            Timeout = Timeout.InfiniteTimeSpan,
        };
        var userAgent = "Currency/" + (typeof(AppServices).Assembly.GetName().Version?.ToString(3) ?? "0.0.0");
        http.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);

        // 顺序即优先级：主来源在前，备用在后
        IRateProvider[] providers =
        [
            new ExchangeRateApiProvider(http, time),
            new CurrencyApiProvider(http, time),
        ];

        var rates = new ExchangeRateService(providers, time, logger);
        var state = new AppStateService(
            new StateRepository(store, () => AppState.CreateDefault(GetSystemCurrencyCode(culture)), logger),
            logger);
        return new AppServices(new MainViewModel(rates, state, new Localizer(language), culture, logger), userAgent);
    }

    /// <summary>系统地区的货币代码，例如 zh-CN 得到 CNY。中性文化没有地区，此时返回 null。</summary>
    public static string? GetSystemCurrencyCode(CultureInfo culture)
    {
        try
        {
            return new RegionInfo(culture.Name).ISOCurrencySymbol;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
