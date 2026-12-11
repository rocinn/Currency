namespace Currency.Presentation.Services;

public enum NoticeKind
{
    Information,
    Success,
    Warning,
    Error,
}

/// <summary>瞬时提示。Presentation 不认识任何控件，由界面层用 Toast 实现。</summary>
public interface INotificationService
{
    void Show(string message, NoticeKind kind);
}
