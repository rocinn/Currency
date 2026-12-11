using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Currency.Core.Currencies;
using Currency.Presentation.Localization;

namespace Currency.Presentation.ViewModels;

/// <summary>添加币种对话框。输入即搜索，Enter 添加后保持打开，可以连续添加。</summary>
public partial class AddCurrencyViewModel : ObservableObject, IDisposable
{
    private readonly Localizer _l;
    private readonly HashSet<string> _added;
    private readonly IReadOnlySet<string>? _rated;

    /// <param name="added">已经加进列表的币种代码。</param>
    /// <param name="rated">当前快照里有汇率的币种代码。还没有快照时传 null，表示不做限制。</param>
    public AddCurrencyViewModel(Localizer localizer, IEnumerable<string> added, IReadOnlySet<string>? rated)
    {
        _l = localizer;
        _added = [.. added];
        _rated = rated;
        _l.PropertyChanged += OnLocalizerPropertyChanged;
        Rebuild();
        SelectedItem = FirstSelectable(forward: true);
    }

    public ObservableCollection<CurrencySearchItemViewModel> Results { get; } = [];

    public Localizer Strings => _l;

    [ObservableProperty] public partial string Query { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddSelectedCommand))]
    public partial CurrencySearchItemViewModel? SelectedItem { get; set; }

    public bool IsEmpty => Results.Count == 0;

    /// <summary>用户要把一个币种加进列表。</summary>
    public event EventHandler<CurrencyInfo>? CurrencyPicked;

    /// <summary>用户要关闭对话框。由界面层执行真正的关闭。</summary>
    public event EventHandler? CloseRequested;

    partial void OnQueryChanged(string value)
    {
        Rebuild();
        SelectedItem = FirstSelectable(forward: true);
    }

    /// <summary>按方向移动选择，跳过不可选的项，到头后绕回另一端。direction 取 1 或 -1。</summary>
    public void MoveSelection(int direction)
    {
        if (Results.Count == 0) return;
        if (SelectedItem is null)
        {
            SelectedItem = FirstSelectable(direction > 0);
            return;
        }
        SelectRelative(SelectedItem, direction);
    }

    public void RequestClose() => CloseRequested?.Invoke(this, EventArgs.Empty);

    public void Dispose() => _l.PropertyChanged -= OnLocalizerPropertyChanged;

    private void OnLocalizerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!string.IsNullOrEmpty(e.PropertyName) && e.PropertyName != nameof(Localizer.Language)) return;

        // 列表项保存的是构造时的本地化快照，语言切换后按原查询重建并恢复选中项
        var selectedCode = SelectedItem?.Currency.Code;
        Rebuild();
        SelectedItem = Results.FirstOrDefault(item => item.Currency.Code == selectedCode && item.IsSelectable)
            ?? FirstSelectable(forward: true);
    }

    private bool CanAddSelected() => SelectedItem is { IsSelectable: true };

    [RelayCommand(CanExecute = nameof(CanAddSelected))]
    private void AddSelected()
    {
        if (SelectedItem is not { IsSelectable: true } item) return;

        item.IsAdded = true;
        _added.Add(item.Currency.Code);
        CurrencyPicked?.Invoke(this, item.Currency);
        SelectRelative(item, 1);
    }

    private void Rebuild()
    {
        Results.Clear();
        foreach (var currency in CurrencyCatalog.Search(Query))
        {
            Results.Add(new CurrencySearchItemViewModel(
                currency,
                _l.CurrencyName(currency),
                _l.CurrencySecondaryName(currency),
                hasRate: _rated?.Contains(currency.Code) ?? true,
                addedText: _l[StringKeys.AlreadyAdded],
                noRateText: _l[StringKeys.NoRate])
            {
                IsAdded = _added.Contains(currency.Code),
            });
        }
        OnPropertyChanged(nameof(IsEmpty));
    }

    private CurrencySearchItemViewModel? FirstSelectable(bool forward) => forward
        ? Results.FirstOrDefault(item => item.IsSelectable)
        : Results.LastOrDefault(item => item.IsSelectable);

    /// <summary>从 <paramref name="anchor"/> 出发按方向找下一个可选项，绕回另一端再找一遍。</summary>
    private void SelectRelative(CurrencySearchItemViewModel anchor, int direction)
    {
        var start = Results.IndexOf(anchor);
        for (var step = 1; step <= Results.Count; step++)
        {
            var index = ((start + direction * step) % Results.Count + Results.Count) % Results.Count;
            if (Results[index].IsSelectable)
            {
                SelectedItem = Results[index];
                return;
            }
        }
        SelectedItem = null;
    }
}
