using Currency.Presentation.Services;

namespace Currency.Presentation.Tests.TestSupport;

internal sealed class FakeNotifications : INotificationService
{
    public List<string> Messages { get; } = [];

    public void Show(string message, NoticeKind kind) => Messages.Add(message);
}
