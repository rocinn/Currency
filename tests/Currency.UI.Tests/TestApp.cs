using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Currency.UI;
using Semi.Avalonia;
using Ursa.Themes.Semi;

[assembly: AvaloniaTestApplication(typeof(Currency.UI.Tests.TestAppBuilder))]

namespace Currency.UI.Tests;

/// <summary>无头测试用的应用：和真实应用一样只加载 Semi 和 Ursa 主题。</summary>
public sealed class TestApp : Application
{
    public override void Initialize()
    {
        var locale = new CultureInfo("en-US");
        Styles.Add(new SemiTheme { Locale = locale });
        Styles.Add(new UrsaSemiTheme { Locale = locale });
    }
}

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
