using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Currency.Presentation.ViewModels;

namespace Currency.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Title = $"Currency v{ResolveAppVersion()}";

        // 窗口图标传多尺寸 .ico：Avalonia 在 Win32 下会按 DPI 从中挑选精确尺寸。
        // 如果传单张 256px 的 PNG，Windows 只能用低质量插值缩到 16/24px，圆角会出现锯齿。
        try
        {
            using var stream = AssetLoader.Open(new Uri("avares://Currency/Assets/currency.ico"));
            Icon = new WindowIcon(stream);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or NotSupportedException)
        {
            // 图标读不出来不影响使用，Windows 会用可执行文件自带的图标
        }

        // 时间在走而应用不轮询：窗口被激活时重新判定一次过期横幅
        Activated += (_, _) => (DataContext as MainViewModel)?.RefreshBannerState();
        Closed += OnClosed;
        Opened += (_, _) => new Currency.Desktop.Platform.FileAppLogger(System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Currency", "logs"))
            .Info($"窗口已显示，启动总耗时 {Program.ElapsedSinceProcessStartMs():F0} ms");
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        // 同步等待，最多 2 秒。关闭窗口后进程马上退出，异步等待来不及完成。
        (DataContext as MainViewModel)?.FlushOnExitAsync().GetAwaiter().GetResult();
    }

    private static string ResolveAppVersion()
    {
        var assembly = Assembly.GetEntryAssembly() ?? typeof(MainWindow).Assembly;
        // 发布时 -p:Version 会写入 InformationalVersion（.NET 默认附带 +<git sha>，去掉构建元数据）
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            return informational.Split('+')[0];
        }

        return assembly.GetName().Version?.ToString(3) ?? "0.0.0";
    }
}
