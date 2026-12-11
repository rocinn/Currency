namespace Currency.Core.Currencies;

/// <summary>一种货币的静态信息。代码和小数位来自 ISO 4217，名称来自 CLDR，符号主要来自维基百科货币符号表。</summary>
public sealed record CurrencyInfo(
    string Code,
    int MinorUnits,
    string EnglishName,
    string ChineseName,
    string Symbol,
    string Pinyin,
    string PinyinInitials);
