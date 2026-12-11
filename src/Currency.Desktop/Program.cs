using System.IO;
using Avalonia;
using Currency.Desktop.Platform;

namespace Currency.Desktop;

internal static class Program
{
    /// <summary>从进程启动到现在过了多少毫秒。用它衡量「启动到可交互」。</summary>
    internal static double ElapsedSinceProcessStartMs() =>
        (DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalMilliseconds;

    // 不要在调用 BuildAvaloniaApp 之前使用任何 Avalonia 或第三方 API，那时它们还没初始化
    [STAThread]
    public static void Main(string[] args)
    {
        var logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Currency", "logs");

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception) FatalErrorBox.Report(exception, logDirectory);
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            // 后台任务里没被观察到的异常只记日志，不让应用退出
            new FileAppLogger(logDirectory).Error("未观测到的任务异常。", e.Exception);
            e.SetObserved();
        };

        try
        {
            var logger = new Currency.Desktop.Platform.FileAppLogger(logDirectory);
            logger.Info($"应用启动，进程已运行 {ElapsedSinceProcessStartMs():F0} ms");
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception exception)
        {
            FatalErrorBox.Report(exception, logDirectory);
            throw;
        }
    }

    // Avalonia 的配置，设计器也会用到
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
#if DEBUG
            .WithDeveloperTools()
#endif
            .LogToTrace();
}
