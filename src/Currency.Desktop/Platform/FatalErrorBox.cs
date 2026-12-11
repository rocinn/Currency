using System.Globalization;
using System.Runtime.InteropServices;

namespace Currency.Desktop.Platform;

/// <summary>未处理异常的最后防线：写日志，弹系统对话框告知日志位置。</summary>
internal static class FatalErrorBox
{
    private const uint MbIconError = 0x00000010;

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MessageBoxW(nint window, string text, string caption, uint type);

    public static void Report(Exception exception, string logDirectory)
    {
        var logPath = logDirectory;
        try
        {
            var logger = new FileAppLogger(logDirectory);
            logger.Error("未处理的异常，应用即将退出。", exception);
            logPath = logger.CurrentLogPath;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        var chinese = string.Equals(
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, "zh", StringComparison.OrdinalIgnoreCase);
        var text = chinese
            ? $"Currency 遇到意外错误，需要关闭。{Environment.NewLine}日志位置：{Environment.NewLine}{logPath}"
            : $"Currency hit an unexpected error and must close.{Environment.NewLine}The log is at:{Environment.NewLine}{logPath}";

        MessageBoxW(nint.Zero, text, "Currency", MbIconError);
    }
}
