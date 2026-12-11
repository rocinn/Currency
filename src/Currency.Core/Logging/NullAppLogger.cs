namespace Currency.Core.Logging;

public sealed class NullAppLogger : IAppLogger
{
    private NullAppLogger() { }

    public static NullAppLogger Instance { get; } = new();

    public void Info(string message) { }

    public void Warning(string message, Exception? exception = null) { }

    public void Error(string message, Exception? exception = null) { }
}
