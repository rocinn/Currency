using Avalonia.Controls.Notifications;
using Currency.Presentation.Services;
using Ursa.Controls;

namespace Currency.UI;

/// <summary>把 ViewModel 的瞬时提示接到 Ursa 的 Toast 上。</summary>
public sealed class ToastAdapter(WindowToastManager manager) : INotificationService
{
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(3);

    public void Show(string message, NoticeKind kind)
    {
        var type = kind switch
        {
            NoticeKind.Success => NotificationType.Success,
            NoticeKind.Warning => NotificationType.Warning,
            NoticeKind.Error => NotificationType.Error,
            _ => NotificationType.Information,
        };
        manager.Show(new Toast(message, type, Duration));
    }
}
