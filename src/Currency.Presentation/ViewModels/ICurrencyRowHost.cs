namespace Currency.Presentation.ViewModels;

/// <summary>行向所属列表请求上移、下移、移除。由 <see cref="MainViewModel"/> 实现。</summary>
public interface ICurrencyRowHost
{
    void MoveUp(CurrencyRowViewModel row);

    void MoveDown(CurrencyRowViewModel row);

    void Remove(CurrencyRowViewModel row);
}
