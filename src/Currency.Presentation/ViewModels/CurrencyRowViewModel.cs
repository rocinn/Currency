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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MenuHeaderText))]
    public partial string DisplayName { get; set; } = string.Empty;

    /// <summary>折算目标下拉菜单项的文本：币种代码 · 显示名。</summary>
    public string MenuHeaderText => $"{Currency.Code} · {DisplayName}";

    private void OnStringsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == nameof(Localizer.Language))
            DisplayName = _strings.CurrencyName(Currency);
    }

    /// <summary>货币符号（如 $、€、£）。符号和代码相同（如 UZS 的符号就是 UZS）时返回空串，不重复显示。</summary>
    public string SymbolText => Currency.Symbol == Currency.Code ? string.Empty : Currency.Symbol;

    public bool HasSymbol => SymbolText.Length > 0;

    /// <summary>比价模式下折算列已自带目标币符号，隐藏右侧货币符号。</summary>
    public bool ShowSymbol => HasSymbol && !IsCompareMode;

    /// <summary>金额框里的文本。基准行只由用户驱动，其余行由程序写入。</summary>
    [ObservableProperty] public partial string AmountText { get; set; } = string.Empty;

    /// <summary>汇率行：1 基准币 = x 行币种。基准行和没有汇率的行是空串。</summary>
    [ObservableProperty] public partial string RateText { get; set; } = string.Empty;

    [ObservableProperty] public partial bool IsBase { get; set; }

    /// <summary>true 表示金额只是占位符（… 或 —）。</summary>
    [ObservableProperty] public partial bool IsPlaceholder { get; set; }

    /// <summary>当前快照里没有这个币种。</summary>
    [ObservableProperty] public partial bool HasNoRate { get; set; }

    /// <summary>当前是否处于折算比价模式。</summary>
    [ObservableProperty] public partial bool IsCompareMode { get; set; }

    /// <summary>折算比价模式下，本行是折算目标行。</summary>
    [ObservableProperty] public partial bool IsCompareTarget { get; set; }

    /// <summary>折算比价模式下，本行是有效折算金额最低的行。</summary>
    [ObservableProperty] public partial bool IsCheapest { get; set; }

    /// <summary>折算比价模式下显示的目标币金额（含货币符号），无有效金额时为 —。</summary>
    [ObservableProperty] public partial string ConvertedText { get; set; } = string.Empty;

    /// <summary>等值换算模式始终显示金额输入框；比价模式的目标行隐藏输入框。</summary>
    public bool ShowAmountInput => !IsCompareTarget;

    /// <summary>比价模式的目标行固定第一行，不显示拖拽手柄。</summary>
    public bool ShowDragHandle => !IsCompareTarget;

    /// <summary>基准行或最省行显示左侧色条。</summary>
    public bool ShowAccent => IsBase || IsCheapest;

    /// <summary>比价模式下有有效折算金额时显示箭头前缀。</summary>
    public bool HasConvertedValue => IsCompareMode && ConvertedText.Length > 0 && ConvertedText != "—";

    partial void OnIsCompareTargetChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowAmountInput));
        OnPropertyChanged(nameof(ShowDragHandle));
    }

    partial void OnIsBaseChanged(bool value) => OnPropertyChanged(nameof(ShowAccent));

    partial void OnIsCheapestChanged(bool value) => OnPropertyChanged(nameof(ShowAccent));

    partial void OnIsCompareModeChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowSymbol));
        OnPropertyChanged(nameof(HasConvertedValue));
    }

    partial void OnConvertedTextChanged(string value) => OnPropertyChanged(nameof(HasConvertedValue));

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
