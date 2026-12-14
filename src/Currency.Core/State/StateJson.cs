using System.Text.Json.Serialization;

namespace Currency.Core.State;

// 磁盘格式。十进制数和时间都用字符串保存，缺失的时间为 null。

internal sealed class AppStateDto
{
    public int SchemaVersion { get; set; }
    public List<string> Currencies { get; set; } = [];
    public string? BaseCurrency { get; set; }
    public string? BaseAmount { get; set; }
    public string? Language { get; set; }
    public string? Mode { get; set; }
    public string? CompareTarget { get; set; }
    public Dictionary<string, string>? CompareAmounts { get; set; }
    public SnapshotDto? RatesCache { get; set; }
}

internal sealed class SnapshotDto
{
    public string? SourceId { get; set; }
    public string? BaseCurrency { get; set; }
    public string? AsOfUtc { get; set; }
    public string? NextUpdateUtc { get; set; }
    public string? EolUtc { get; set; }
    public string? FetchedUtc { get; set; }
    public Dictionary<string, string>? Rates { get; set; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
[JsonSerializable(typeof(AppStateDto))]
internal sealed partial class StateJsonContext : JsonSerializerContext;
