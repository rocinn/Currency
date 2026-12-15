using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Currency.Core.Conversion;
using Currency.Core.Currencies;
using Currency.Core.Exchange;
using Currency.Core.Logging;
using Currency.Core.State;
using Currency.Presentation.Localization;
using Currency.Presentation.Services;

namespace Currency.Presentation.ViewModels;

public partial class MainViewModel : ObservableObject, ICurrencyRowHost
{
    private static readonly TimeSpan FlushTimeout = TimeSpan.FromSeconds(2);

    private readonly ExchangeRateService _rates;
    private readonly AppStateService _state;
    private readonly Localizer _l;
    private readonly CultureInfo _culture;
    private readonly IAppLogger _logger;

    private readonly List<(string Message, NoticeKind Kind)> _pendingNotices = [];

    private ConversionTable? _table;
    private string? _baseCurrency;
    private decimal? _baseAmount;
    private string _compareTarget = "CNY";
    private readonly Dictionary<string, decimal> _compareAmounts = new(StringComparer.Ordinal);
    private INotificationService? _notifications;
    private RateProviderErrorKind? _errorKind;
    private bool _firstRefreshFinished;

    public MainViewModel(
        ExchangeRateService rates,
        AppStateService state,
        Localizer localizer,
        CultureInfo culture,
        IAppLogger logger)
    {
        _rates = rates;
        _state = state;
        _l = localizer;
        _culture = culture;
        _logger = logger;
        _l.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Localizer.Language))
            {
                OnPropertyChanged(nameof(CurrentLanguageName));
                OnPropertyChanged(nameof(IsZhHansSelected));
                OnPropertyChanged(nameof(IsEnglishSelected));
                OnPropertyChanged(nameof(CompareTargetName));
            }
        };
        Rows.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));
        Initialization = InitializeAsync();
    }

    /// <summary>启动流程：读状态、建行、显示。等它完成后再访问 <see cref="Rows"/>。</summary>
    public Task Initialization { get; }

    public ObservableCollection<CurrencyRowViewModel> Rows { get; } = [];

    public Localizer Strings => _l;

    /// <summary>语言下拉按钮上显示的当前语言名称。</summary>
    public string CurrentLanguageName => _l.Language == AppLanguage.ZhHans ? "简体中文" : "English";

    /// <summary>下拉菜单中简体中文项的勾选状态。</summary>
    public bool IsZhHansSelected => _l.Language == AppLanguage.ZhHans;

    /// <summary>下拉菜单中 English 项的勾选状态。</summary>
    public bool IsEnglishSelected => _l.Language == AppLanguage.English;

    /// <summary>
    /// 瞬时提示，由界面层在视图进入可视化树后设置。
    /// 启动流程可能在构造函数里就同步跑完，那时还没有界面层，所以先排队，设好之后补发。
    /// </summary>
    public INotificationService? Notifications
    {
        get => _notifications;
        set
        {
            _notifications = value;
            if (value is null) return;
            foreach (var (message, kind) in _pendingNotices) value.Show(message, kind);
            _pendingNotices.Clear();
        }
    }

    public bool IsEmpty => Rows.Count == 0;

    /// <summary>用户点了「添加币种」或按了 Ctrl+F。由界面层弹出添加对话框。</summary>
    public event EventHandler? AddCurrencyRequested;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    public partial bool IsRefreshing { get; set; }

    /// <summary>工具栏上的「更新于 …」。没有快照时是「尚未获取汇率」。</summary>
    [ObservableProperty] public partial string StatusText { get; set; } = string.Empty;

    [ObservableProperty] public partial string? SourceLinkText { get; set; }

    [ObservableProperty] public partial Uri? SourceUri { get; set; }

    /// <summary>红色横幅：获取失败，带「重试」。优先级最高。</summary>
    [ObservableProperty] public partial string? ErrorBannerText { get; set; }

    /// <summary>琥珀色横幅：数据超过 24 小时没更新。</summary>
    [ObservableProperty] public partial string? WarningBannerText { get; set; }

    /// <summary>信息横幅：数据源公布了停用时间。</summary>
    [ObservableProperty] public partial string? InfoBannerText { get; set; }

    [RelayCommand]
    private void OpenAddDialog() => AddCurrencyRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>从语言下拉菜单选择目标语言；选择当前语言时不重复刷新或保存。</summary>
    [RelayCommand]
    private void SetLanguage(string? code)
    {
        if (AppLanguageResolver.FromStoredCode(code) is not { } target || target == _l.Language) return;
        _l.SetLanguage(target);
        RefreshDisplay();
        SaveSoon();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBaseMode))]
    [NotifyPropertyChangedFor(nameof(SelectedModeIndex))]
    public partial bool IsCompareMode { get; set; }

    public bool IsBaseMode => !IsCompareMode;

    /// <summary>模式标签页的选中索引：0 为等值换算，1 为折算比价。</summary>
    public int SelectedModeIndex
    {
        get => IsCompareMode ? 1 : 0;
        set => SetCompareMode(value == 1);
    }

    public string CompareTargetCode => _compareTarget;

    public string CompareTargetName => CurrencyCatalog.Find(_compareTarget) is { } info
        ? _l.CurrencyName(info)
        : _compareTarget;

    [RelayCommand]
    private void SetMode(string? mode) => SetCompareMode(mode == "compare");

    public void SetCompareMode(bool compare)
    {
        if (IsCompareMode == compare) return;
        IsCompareMode = compare;
        if (compare) EnsureCompareTargetValid(moveToTop: true);
        UpdateFlags();
        RefreshDisplay();
        SaveSoon();
    }

    [RelayCommand]
    private void SetCompareTarget(string? code)
    {
        if (!IsCompareMode || code is null || code == _compareTarget) return;
        if (!Rows.Any(row => row.Currency.Code == code)) return;

        _compareTarget = code;
        EnsureCompareTargetValid(moveToTop: true);
        UpdateFlags();
        RefreshDisplay();
        SaveSoon();
    }

    private void NotifyCompareTargetChanged()
    {
        OnPropertyChanged(nameof(CompareTargetCode));
        OnPropertyChanged(nameof(CompareTargetName));
    }

    private void EnsureCompareTargetValid(bool moveToTop)
    {
        if (Rows.Count == 0)
        {
            _compareTarget = "CNY";
        }
        else if (!Rows.Any(row => row.Currency.Code == _compareTarget))
        {
            _compareTarget = Rows[0].Currency.Code;
        }

        if (moveToTop)
        {
            var targetIndex = Rows.ToList().FindIndex(row => row.Currency.Code == _compareTarget);
            if (targetIndex > 0) Rows.Move(targetIndex, 0);
        }
        NotifyCompareTargetChanged();
    }

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private Task Refresh() => RefreshCoreAsync(manual: true);

    private bool CanRefresh() => !IsRefreshing;

    private async Task RefreshCoreAsync(bool manual)
    {
        if (IsRefreshing) return;
        if (manual && _rates.IsInManualCooldown())
        {
            Notify(StringKeys.AlreadyLatest, NoticeKind.Information);
            return;
        }

        IsRefreshing = true;
        var previousAsOf = _rates.Snapshot?.AsOfUtc;
        RefreshResult result;
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            result = await _rates.RefreshAsync(timeout.Token);
        }
        finally
        {
            IsRefreshing = false;
            _firstRefreshFinished = true;
        }

        _errorKind = result.Succeeded ? null : result.ErrorKind;

        // 成功和失败都要重画：失败时把首次加载的 … 换成 —，并显示错误横幅
        RefreshDisplay();

        if (!result.Succeeded) return;
        if (manual && previousAsOf == _rates.Snapshot?.AsOfUtc)
        {
            Notify(StringKeys.AlreadyLatest, NoticeKind.Information);
        }
        SaveSoon();   // 把新的快照写进缓存
    }

    /// <summary>按快照更新状态栏文字、来源链接和三条横幅。</summary>
    private void UpdateStatus()
    {
        var snapshot = _rates.Snapshot;
        if (snapshot is null)
        {
            StatusText = _l[StringKeys.NotFetched];
            SourceLinkText = null;
            SourceUri = null;
        }
        else
        {
            StatusText = _l.Format(StringKeys.UpdatedAt, _l.FormatTime(snapshot.AsOfUtc));
            SourceLinkText = SourceLinks.TextFor(snapshot.SourceId);
            SourceUri = SourceLinks.UriFor(snapshot.SourceId);
        }

        RefreshBannerState();
    }

    /// <summary>重新判定三条横幅。窗口被激活时也调用，因为时间在走而应用不轮询。</summary>
    public void RefreshBannerState()
    {
        var snapshot = _rates.Snapshot;

        // 优先级：无法获取汇率 > 数据可能已过期 > 数据源将停用。同一时刻只显示一条。
        if (_errorKind is { } kind)
        {
            ErrorBannerText = _l.Format(StringKeys.FetchFailed, _l[ErrorMessageKey(kind)]);
            WarningBannerText = null;
            InfoBannerText = null;
            return;
        }

        ErrorBannerText = null;
        WarningBannerText = snapshot is not null && _rates.IsStale()
            ? _l.Format(StringKeys.Stale, _l.FormatTime(snapshot.AsOfUtc))
            : null;
        InfoBannerText = WarningBannerText is null && snapshot?.EolUtc is { } endOfLife
            ? _l.Format(StringKeys.SourceEol, _l.FormatTime(endOfLife))
            : null;
    }

    private static string ErrorMessageKey(RateProviderErrorKind kind) => kind switch
    {
        RateProviderErrorKind.Network => StringKeys.NetworkError,
        RateProviderErrorKind.RateLimited => StringKeys.RateLimited,
        _ => StringKeys.GenericError,
    };

    private async Task InitializeAsync()
    {
        StateLoadResult loaded;
        try
        {
            loaded = await _state.LoadAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.Error("加载状态失败，改用默认状态。", ex);
            loaded = new StateLoadResult(AppState.CreateDefault("USD"), WasReset: false);
        }

        if (loaded.WasReset) Notify(StringKeys.StateReset, NoticeKind.Warning);
        if (AppLanguageResolver.FromStoredCode(loaded.State.Language) is { } savedLanguage)
            _l.SetLanguage(savedLanguage);
        BuildRows(loaded.State);
        RefreshDisplay();

        // 启动时只在必要时刷新：没有缓存，或数据方已经公布了更新
        if (_rates.ShouldAutoRefresh()) await RefreshCoreAsync(manual: false);
    }

    private void BuildRows(AppState state)
    {
        Rows.Clear();
        foreach (var code in state.Currencies)
        {
            if (CurrencyCatalog.Find(code) is { } info) Rows.Add(CreateRow(info));
        }

        _baseCurrency = state.BaseCurrency is { } saved && Rows.Any(row => row.Currency.Code == saved)
            ? saved
            : Rows.FirstOrDefault()?.Currency.Code;
        _baseAmount = state.BaseAmount;
        IsCompareMode = state.Mode == "compare";
        _compareTarget = state.CompareTarget ?? "CNY";
        _compareAmounts.Clear();
        if (state.CompareAmounts is { } savedAmounts)
        {
            foreach (var (code, value) in savedAmounts) _compareAmounts[code] = value;
        }
        EnsureCompareTargetValid(moveToTop: IsCompareMode);
        _rates.AdoptCachedSnapshot(state.CachedSnapshot);
        UpdateFlags();
    }

    private CurrencyRowViewModel CreateRow(CurrencyInfo info)
    {
        var row = new CurrencyRowViewModel(info, _l, this);
        row.UserEditedAmount += OnUserEditedAmount;
        row.EditingEnded += OnEditingEnded;
        return row;
    }

    private void OnUserEditedAmount(object? sender, CurrencyRowViewModel row)
    {
        if (IsCompareMode)
        {
            if (row.Currency.Code == _compareTarget) return;
            if (AmountParser.Parse(row.AmountText, _culture) is { } compareAmount && compareAmount > 0)
                _compareAmounts[row.Currency.Code] = compareAmount;
            else
                _compareAmounts.Remove(row.Currency.Code);
            RefreshDisplay();
            SaveSoon();
            return;
        }

        // 编辑哪行，哪行即基准。金额为 null 表示当前输入无效。
        _baseCurrency = row.Currency.Code;
        _baseAmount = AmountParser.Parse(row.AmountText, _culture);
        RefreshDisplay();
        SaveSoon();
    }

    private void OnEditingEnded(object? sender, CurrencyRowViewModel row)
    {
        // 基准行失焦后补全格式。输入无效时保留用户原样。
        if (row.IsBase && _baseAmount is { } amount)
        {
            row.SetAmountFromProgram(AmountFormatter.Format(amount, row.Currency.MinorUnits, _culture));
            row.IsPlaceholder = false;
        }
        else if (IsCompareMode && !row.IsCompareTarget && _compareAmounts.TryGetValue(row.Currency.Code, out var compareAmount))
        {
            row.SetAmountFromProgram(AmountFormatter.Format(compareAmount, row.Currency.MinorUnits, _culture));
            row.IsPlaceholder = false;
        }
    }

    /// <summary>重建系数表，然后刷新所有行的金额、汇率行和标记，最后更新状态栏和横幅。</summary>
    private void RefreshDisplay()
    {
        var baseCode = IsCompareMode ? _compareTarget : _baseCurrency;
        _table = _rates.Snapshot is { } snapshot && baseCode is not null
            && ConversionTable.TryCreate(snapshot, baseCode, out var table)
            ? table
            : null;

        CurrencyRowViewModel? cheapestRow = null;
        decimal? cheapestValue = null;
        var targetInfo = CurrencyCatalog.Find(_compareTarget);

        foreach (var row in Rows)
        {
            var hasRate = _table?.Contains(row.Currency.Code) == true;
            row.IsCompareMode = IsCompareMode;
            row.IsCompareTarget = IsCompareMode && row.Currency.Code == _compareTarget;
            row.IsCheapest = false;
            row.HasNoRate = _table is not null && !hasRate && !row.IsCompareTarget;

            if (row.IsCompareTarget)
            {
                row.IsBase = false;
                row.RateText = _l[StringKeys.TargetRowHint];
                row.ConvertedText = string.Empty;
                row.SetAmountFromProgram(string.Empty);
                row.IsPlaceholder = false;
                continue;
            }

            if (IsCompareMode)
            {
                row.IsBase = false;
                row.RateText = hasRate
                    ? _l.Format(
                        StringKeys.RateLine,
                        row.Currency.Code,
                        AmountFormatter.Format(1m / _table![row.Currency.Code], row.Currency.MinorUnits, _culture),
                        _compareTarget)
                    : string.Empty;

                var hasAmount = _compareAmounts.TryGetValue(row.Currency.Code, out var amount);
                if (!row.IsEditing)
                {
                    row.SetAmountFromProgram(hasAmount
                        ? AmountFormatter.Format(amount, row.Currency.MinorUnits, _culture)
                        : string.Empty);
                    row.IsPlaceholder = false;
                }

                if (hasAmount && hasRate && targetInfo is not null)
                {
                    var converted = amount / _table![row.Currency.Code];
                    row.ConvertedText = targetInfo.Symbol + " "
                        + AmountFormatter.Format(converted, targetInfo.MinorUnits, _culture);
                    if (cheapestValue is null || converted < cheapestValue)
                    {
                        cheapestValue = converted;
                        cheapestRow = row;
                    }
                }
                else
                {
                    row.ConvertedText = "—";
                }
                continue;
            }

            // 以下为原有等值换算逻辑
            row.IsBase = row.Currency.Code == _baseCurrency;
            row.ConvertedText = string.Empty;
            row.RateText = hasRate && !row.IsBase
                ? _l.Format(
                    StringKeys.RateLine,
                    _baseCurrency!,
                    AmountFormatter.Format(_table![row.Currency.Code], row.Currency.MinorUnits, _culture),
                    row.Currency.Code)
                : string.Empty;

            if (row.IsBase)
            {
                // 正在输入的基准行不回写，否则光标会跳
                if (!row.IsEditing) RefreshBaseText(row);
                continue;
            }

            if (hasRate && _baseAmount is { } baseAmount)
            {
                row.SetAmountFromProgram(AmountFormatter.Format(baseAmount * _table![row.Currency.Code], row.Currency.MinorUnits, _culture));
                row.IsPlaceholder = false;
            }
            else
            {
                // 首次加载还没有快照时显示 …；拿不到快照、快照里没有这个币种、或基准金额无效时显示 —
                row.SetAmountFromProgram(_table is null && !_firstRefreshFinished ? "…" : "—");
                row.IsPlaceholder = true;
            }
        }

        if (cheapestRow is not null) cheapestRow.IsCheapest = true;
        UpdateStatus();
    }

    private void RefreshBaseText(CurrencyRowViewModel row)
    {
        if (_baseAmount is { } amount)
        {
            row.SetAmountFromProgram(AmountFormatter.Format(amount, row.Currency.MinorUnits, _culture));
        }
        row.IsPlaceholder = false;
    }

    private void UpdateFlags()
    {
        for (var index = 0; index < Rows.Count; index++)
        {
            // 比价模式下目标行固定在第一行：目标行不可下移，紧邻目标行的普通行不可上移
            var isTarget = IsCompareMode && Rows[index].Currency.Code == _compareTarget;
            var isAfterTarget = IsCompareMode && index > 0 && Rows[index - 1].Currency.Code == _compareTarget;
            Rows[index].CanMoveUp = index > 0 && !isTarget && !isAfterTarget;
            Rows[index].CanMoveDown = index < Rows.Count - 1 && !isTarget;
        }
    }

    public void MoveUp(CurrencyRowViewModel row) => MoveRow(row, -1);

    public void MoveDown(CurrencyRowViewModel row) => MoveRow(row, 1);

    private void MoveRow(CurrencyRowViewModel row, int offset)
    {
        var index = Rows.IndexOf(row);
        var target = index + offset;
        if (index < 0 || target < 0 || target >= Rows.Count) return;

        Rows.Move(index, target);
        EnsureCompareTargetValid(moveToTop: IsCompareMode);
        UpdateFlags();
        SaveSoon();
    }

    /// <summary>
    /// 拖拽落位：insertionIndex 是「放到第 k 个容器之前」的插入点。
    /// 比价模式钳制 k ≥ 1（目标行钉在第一行）；k 等于原索引或原索引 + 1 时原地放回，不移动、不保存。
    /// </summary>
    public void MoveRowTo(CurrencyRowViewModel row, int insertionIndex)
    {
        var index = Rows.IndexOf(row);
        if (index < 0) return;
        if (IsCompareMode && row.IsCompareTarget) return;

        if (IsCompareMode) insertionIndex = Math.Max(insertionIndex, 1);
        insertionIndex = Math.Clamp(insertionIndex, 0, Rows.Count);

        var newIndex = insertionIndex > index ? insertionIndex - 1 : insertionIndex;
        if (newIndex == index) return;

        Rows.Move(index, newIndex);
        EnsureCompareTargetValid(moveToTop: IsCompareMode);
        UpdateFlags();
        SaveSoon();
    }

    public void Remove(CurrencyRowViewModel row)
    {
        var index = Rows.IndexOf(row);
        if (index < 0) return;

        var wasBase = row.Currency.Code == _baseCurrency;
        Rows.RemoveAt(index);
        _compareAmounts.Remove(row.Currency.Code);
        EnsureCompareTargetValid(moveToTop: IsCompareMode);

        if (Rows.Count == 0)
        {
            _baseCurrency = null;
            _baseAmount = null;
        }
        else if (wasBase)
        {
            // 优先取下一行，否则取上一行；等值模式金额沿用该行当前显示值，比价模式回退为 1
            var successor = Rows[Math.Min(index, Rows.Count - 1)];
            _baseCurrency = successor.Currency.Code;
            _baseAmount = IsCompareMode ? 1m : AmountParser.Parse(successor.AmountText, _culture) ?? 1m;
        }

        UpdateFlags();
        RefreshDisplay();
        SaveSoon();
    }

    public void AddCurrency(CurrencyInfo currency)
    {
        if (Rows.Any(row => row.Currency.Code == currency.Code)) return;

        Rows.Add(CreateRow(currency));
        if (Rows.Count == 1)
        {
            _baseCurrency = currency.Code;
            _baseAmount = 1m;
        }

        EnsureCompareTargetValid(moveToTop: IsCompareMode);
        UpdateFlags();
        RefreshDisplay();
        SaveSoon();
    }

    /// <summary>为添加对话框准备 ViewModel：带上已添加的币种和当前有汇率的币种。</summary>
    public AddCurrencyViewModel CreateAddCurrencyViewModel()
    {
        var added = Rows.Select(row => row.Currency.Code);
        IReadOnlySet<string>? rated = _rates.Snapshot is { } snapshot
            ? snapshot.Rates.Keys.ToHashSet(StringComparer.Ordinal)
            : null;

        var viewModel = new AddCurrencyViewModel(_l, added, rated);
        viewModel.CurrencyPicked += (_, currency) => AddCurrency(currency);
        return viewModel;
    }

    /// <summary>窗口关闭前调用，等未完成的保存写完。</summary>
    public Task<bool> FlushOnExitAsync() => _state.FlushAsync(FlushTimeout);

    private AppState BuildState() => new(
        Rows.Select(row => row.Currency.Code).ToArray(),
        _baseCurrency,
        _baseAmount,
        _rates.Snapshot,
        AppLanguageResolver.ToStoredCode(_l.Language),
        IsCompareMode ? "compare" : null,
        _compareTarget,
        _compareAmounts.Count > 0 ? new Dictionary<string, decimal>(_compareAmounts, StringComparer.Ordinal) : null);

    private void SaveSoon() => _ = SaveAndReportAsync();

    private async Task SaveAndReportAsync()
    {
        try
        {
            await _state.SaveAsync(BuildState());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Notify(StringKeys.StateSaveFailed, NoticeKind.Error);
        }
    }

    private void Notify(string key, NoticeKind kind)
    {
        var message = _l[key];
        if (_notifications is { } service) service.Show(message, kind);
        else _pendingNotices.Add((message, kind));
    }
}
