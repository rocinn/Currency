using System.IO;
using Currency.Core.State;

namespace Currency.Desktop.Platform;

/// <summary>状态文件：%APPDATA%\Currency\state.json。写入是先写临时文件再覆盖。</summary>
public sealed class FileStateStore(string filePath) : IAppStateStore
{
    public FileStateStore()
        : this(DefaultPath())
    {
    }

    public string FilePath { get; } = filePath;

    public async Task<byte[]?> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(FilePath)) return null;
        return await File.ReadAllBytesAsync(FilePath, cancellationToken).ConfigureAwait(false);
    }

    public async Task WriteAsync(byte[] data, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var temporary = FilePath + ".tmp";
        await File.WriteAllBytesAsync(temporary, data, cancellationToken).ConfigureAwait(false);
        File.Move(temporary, FilePath, overwrite: true);
    }

    public Task BackupAsync(CancellationToken cancellationToken)
    {
        if (File.Exists(FilePath)) File.Move(FilePath, FilePath + ".bak", overwrite: true);
        return Task.CompletedTask;
    }

    private static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Currency",
        "state.json");
}
