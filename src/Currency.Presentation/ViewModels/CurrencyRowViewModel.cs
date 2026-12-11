using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Currency.Core.Currencies;
using Currency.Presentation.Localization;

namespace Currency.Presentation.ViewModels;

public partial class CurrencyRowViewModel : ObservableObject
{
    private readonly ICurrencyRowHost _host;
    private readonly Localizer _strings;
    private bool _isProgrammatic;

    public CurrencyRowViewModel(CurrencyInfo currency, Localizer strings, ICurrencyRowHost host)
    {
        Currency = currency;
        Strings = strings;
        _strings = strings;
        _host = host;
        DisplayName = strings.CurrencyName(currency);
        _strings.PropertyChanged += OnStringsPropertyChanged;
    }

    public CurrencyInfo Currency { get; }

    /// <summary>界面文案。行内的菜单和标签直接绑定它。</summary>
    public Localizer Strings { get; }

    [ObservableProperty] public partial string DisplayName { get; set; } = string.Empty;

    private void OnStringsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(Localizer.Language))
            DisplayName = _strings.CurrencyName(Currency);
    }

    /// <summary>货币符号（如 $、€、£）。符号和代码相同（如 UZS 的符号就是 UZS）时返回空串，不重复显示。</summary>
    public string SymbolText => Currency.Symbol == Currency.Code ? string.Empty : Currency.Symbol;

    public bool HasSymbol => SymbolText.Length > 0;

    /// <summary>金额框里的文本。基准行只由用户驱动，其余行由程序写入。</summary>
    [ObservableProperty] public partial string AmountText { get; set; } = string.Empty;

    /// <summary>汇率行：1 基准币 = x 行币种。基准行和没有汇率的行是空串。</summary>
    [ObservableProperty] public partial string RateText { get; set; } = string.Empty;

    [ObservableProperty] public partial bool IsBase { get; set; }

    /// <summary>true 表示金额只是占位符（… 或 —）。</summary>
    [ObservableProperty] public partial bool IsPlaceholder { get; set; }

    /// <summary>当前快照里没有这个币种。</summary>
    [ObservableProperty] public partial bool HasNoRate { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand))]
    public partial bool CanMoveUp { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MoveDownCommand))]
    public partial bool CanMoveDown { get; set; }

    /// <summary>金额框是否有焦点。由视图在获得和失去焦点时调用 <see cref="BeginEdit"/> 和 <see cref="EndEdit"/>。</summary>
    [ObservableProperty] public partial bool IsEditing { get; set; }

    /// <summary>用户在金额框里改了文本。只有这种改动才会让本行成为基准。</summary>
    public event EventHandler<CurrencyRowViewModel>? UserEditedAmount;

    /// <summary>金额框失焦。</summary>
    public event EventHandler<CurrencyRowViewModel>? EditingEnded;

    partial void OnAmountTextChanged(string value)
    {
        // 程序写入的文本不算用户编辑。否则刷新汇率时，正在聚焦的那一行会被误判成基准
        if (!_isProgrammatic) UserEditedAmount?.Invoke(this, this);
    }

    /// <summary>由程序写入金额，不触发 <see cref="UserEditedAmount"/>。</summary>
    public void SetAmountFromProgram(string text)
    {
        _isProgrammatic = true;
        AmountText = text;
        _isProgrammatic = false;
    }

    public void BeginEdit() => IsEditing = true;

    public void EndEdit()
    {
        if (!IsEditing) return;
        IsEditing = false;
        EditingEnded?.Invoke(this, this);
    }

    // 菜单直接绑定行自己的命令，命令再转给所属列表
    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() => _host.MoveUp(this);

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() => _host.MoveDown(this);

    [RelayCommand]
    private void Remove() => _host.Remove(this);
}
