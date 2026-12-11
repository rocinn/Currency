using Currency.Core.Logging;

namespace Currency.Presentation.Tests.TestSupport;

internal sealed class CollectingLogger(List<string> lines) : IAppLogger
{
    public void Info(string message) => lines.Add("INF " + message);

    public void Warning(string message, Exception? exception = null) => lines.Add("WRN " + message);

    public void Error(string message, Exception? exception = null) => lines.Add("ERR " + message);
}
