namespace Currency.Core.State;

/// <summary>状态文件的字节读写。桌面宿主用文件实现，以后的 Web 宿主用 localStorage 实现。</summary>
public interface IAppStateStore
{
    /// <summary>文件不存在时返回 null。</summary>
    Task<byte[]?> ReadAsync(CancellationToken cancellationToken);

    /// <summary>原子替换：先写临时文件，再覆盖目标文件。</summary>
    Task WriteAsync(byte[] data, CancellationToken cancellationToken);

    /// <summary>把当前文件改名备份，供损坏后人工排查。文件不存在时什么都不做。</summary>
    Task BackupAsync(CancellationToken cancellationToken);
}
