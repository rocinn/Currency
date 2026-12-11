using CommunityToolkit.Mvvm.ComponentModel;
using Currency.Core.Currencies;

namespace Currency.Presentation.ViewModels;

public partial class CurrencySearchItemViewModel : ObservableObject
{
    public CurrencySearchItemViewModel(
        CurrencyInfo currency,
        string name,
        string secondaryName,
        bool hasRate,
        string addedText,
        string noRateText)
    {
        Currency = currency;
        Name = name;
        SecondaryName = secondaryName;
        HasNoRate = !hasRate;
        AddedText = addedText;
        NoRateText = noRateText;
    }

    public CurrencyInfo Currency { get; }

    public string Code => Currency.Code;

    public string Name { get; }

    /// <summary>另一种语言的币种名，帮助辨认。</summary>
    public string SecondaryName { get; }

    public string AddedText { get; }

    public string NoRateText { get; }

    public bool HasNoRate { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSelectable))]
    [NotifyPropertyChangedFor(nameof(SelectionOpacity))]
    public partial bool IsAdded { get; set; }

    public bool IsSelectable => !IsAdded && !HasNoRate;

    public double SelectionOpacity => IsSelectable ? 1.0 : 0.45;
}
