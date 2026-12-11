using System.IO;
using Currency.Core.Logging;

namespace Currency.Desktop.Platform;

/// <summary>极简文件日志：%APPDATA%\Currency\logs\app-yyyyMMdd.log，单个不超过 1 MB，保留最近 7 个。</summary>
public sealed class FileAppLogger : IAppLogger
{
    private const long MaxBytes = 1024 * 1024;
    private const int KeepFiles = 7;

    private readonly object _gate = new();

    public FileAppLogger(string directory)
    {
        LogDirectory = directory;
        Directory.CreateDirectory(directory);
    }

    public string LogDirectory { get; }

    public string CurrentLogPath => Path.Combine(LogDirectory, $"app-{DateTime.Now:yyyyMMdd}.log");

    public void Info(string message) => Write("INF", message, null);

    public void Warning(string message, Exception? exception = null) => Write("WRN", message, exception);

    public void Error(string message, Exception? exception = null) => Write("ERR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        // 日志永远不能让应用崩溃
        try
        {
            lock (_gate)
            {
                var path = CurrentLogPath;
                if (File.Exists(path) && new FileInfo(path).Length > MaxBytes) Roll(path);
                File.AppendAllText(path, $"{DateTimeOffset.Now:yyyy-MM-dd'T'HH:mm:ss.fffzzz} {level} {message}{Environment.NewLine}");
                if (exception is not null) File.AppendAllText(path, exception + Environment.NewLine);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static void Roll(string path)
    {
        var directory = Path.GetDirectoryName(path)!;
        for (var index = 1; ; index++)
        {
            var candidate = Path.Combine(directory, $"app-{DateTime.Now:yyyyMMdd}-{index}.log");
            if (!File.Exists(candidate))
            {
                File.Move(path, candidate);
                return;
            }
        }
    }

    private void Trim()
    {
        var logs = Directory.GetFiles(LogDirectory, "app-*.log")
            .OrderBy(File.GetLastWriteTimeUtc)
            .ToList();
        while (logs.Count > KeepFiles)
        {
            File.Delete(logs[0]);
            logs.RemoveAt(0);
        }
    }
}
