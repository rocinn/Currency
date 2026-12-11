namespace Currency.Core.Logging;

/// <summary>极简日志接口，由宿主实现，避免核心层依赖任何日志库。</summary>
public interface IAppLogger
{
    void Info(string message);
    void Warning(string message, Exception? exception = null);
    void Error(string message, Exception? exception = null);
}
