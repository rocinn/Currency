using System.Globalization;
using System.Text.Json;
using Currency.Core.Currencies;
using Currency.Core.Exchange;
using Currency.Core.Logging;

namespace Currency.Core.State;

public sealed record StateLoadResult(AppState State, bool WasReset);

/// <summary>在 <see cref="AppState"/> 和磁盘格式之间转换，并处理损坏、版本迁移和加载校验。</summary>
public sealed class StateRepository(IAppStateStore store, Func<AppState> defaultStateFactory, IAppLogger logger)
{
    public const int CurrentSchemaVersion = 1;

    public async Task<StateLoadResult> LoadAsync(CancellationToken cancellationToken)
    {
        byte[]? bytes;
        try
        {
            bytes = await store.ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.Warning("读取状态文件失败，改用默认状态。", ex);
            return new StateLoadResult(defaultStateFactory(), WasReset: false);
        }

        if (bytes is null || bytes.Length == 0) return new StateLoadResult(defaultStateFactory(), WasReset: false);

        try
        {
            var dto = JsonSerializer.Deserialize(bytes, StateJsonContext.Default.AppStateDto)
                      ?? throw new JsonException("状态文件内容为空。");
            if (dto.SchemaVersion > CurrentSchemaVersion)
                throw new JsonException($"状态文件版本 {dto.SchemaVersion} 比程序支持的 {CurrentSchemaVersion} 新。");
            return new StateLoadResult(FromDto(dto), WasReset: false);
        }
        catch (Exception ex) when (ex is JsonException or FormatException or OverflowException or ArgumentException or InvalidOperationException)
        {
            logger.Error("状态文件损坏或版本过新，已备份并恢复默认。", ex);
            try
            {
                await store.BackupAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception backupEx) when (backupEx is IOException or UnauthorizedAccessException)
            {
                logger.Warning("备份损坏的状态文件失败。", backupEx);
            }
            return new StateLoadResult(defaultStateFactory(), WasReset: true);
        }
    }

    public async Task SaveAsync(AppState state, CancellationToken cancellationToken)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(ToDto(state), StateJsonContext.Default.AppStateDto);
        await store.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
    }

    private static AppStateDto ToDto(AppState state)
    {
        var dto = new AppStateDto
        {
            SchemaVersion = CurrentSchemaVersion,
            Currencies = state.Currencies.ToList(),
            BaseCurrency = state.BaseCurrency,
            BaseAmount = state.BaseAmount?.ToString(CultureInfo.InvariantCulture),
            Language = state.Language,
            Mode = state.Mode == "compare" ? "compare" : null,
            CompareTarget = state.CompareTarget,
            CompareAmounts = state.CompareAmounts?
                .ToDictionary(pair => pair.Key, pair => pair.Value.ToString(CultureInfo.InvariantCulture), StringComparer.Ordinal),
        };

        if (state.CachedSnapshot is { } snapshot)
        {
            dto.RatesCache = new SnapshotDto
            {
                SourceId = snapshot.SourceId,
                BaseCurrency = snapshot.BaseCurrency,
                AsOfUtc = FormatTime(snapshot.AsOfUtc),
                NextUpdateUtc = snapshot.NextUpdateUtc is { } next ? FormatTime(next) : null,
                EolUtc = snapshot.EolUtc is { } eol ? FormatTime(eol) : null,
                FetchedUtc = FormatTime(snapshot.FetchedUtc),
                Rates = snapshot.Rates.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value.ToString(CultureInfo.InvariantCulture),
                    StringComparer.Ordinal),
            };
        }
        return dto;
    }

    private static AppState FromDto(AppStateDto dto)
    {
        var currencies = (dto.Currencies ?? [])
            .Where(CurrencyCatalog.Contains)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var snapshot = FromSnapshotDto(dto.RatesCache);
        decimal? amount = decimal.TryParse(dto.BaseAmount, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
        var language = dto.Language is "zh-Hans" or "en" ? dto.Language : null;
        var mode = dto.Mode == "compare" ? "compare" : null;
        var compareTarget = dto.CompareTarget is { } target && currencies.Contains(target)
            ? target
            : currencies.Contains("CNY") ? "CNY" : currencies.FirstOrDefault();
        Dictionary<string, decimal>? compareAmounts = null;
        if (dto.CompareAmounts is { } storedAmounts)
        {
            compareAmounts = new Dictionary<string, decimal>(StringComparer.Ordinal);
            foreach (var (amountCode, text) in storedAmounts)
            {
                if (currencies.Contains(amountCode)
                    && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                    && value > 0)
                {
                    compareAmounts[amountCode] = value;
                }
            }
        }

        if (currencies.Count == 0) return new AppState(currencies, null, null, snapshot, language, mode, compareTarget, compareAmounts);

        var baseCurrency = dto.BaseCurrency is { } code && currencies.Contains(code) ? code : currencies[0];
        return new AppState(currencies, baseCurrency, amount ?? 1m, snapshot, language, mode, compareTarget, compareAmounts);
    }

    private static RateSnapshot? FromSnapshotDto(SnapshotDto? dto)
    {
        if (dto is null
            || dto.SourceId is null
            || dto.BaseCurrency is null
            || dto.Rates is null
            || !TryParseTime(dto.AsOfUtc, out var asOfUtc)
            || !TryParseTime(dto.FetchedUtc, out var fetchedUtc))
        {
            return null;
        }

        var rates = new Dictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var (code, text) in dto.Rates)
        {
            if (CurrencyCatalog.Contains(code)
                && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var rate)
                && rate > 0)
            {
                rates[code] = rate;
            }
        }

        TryParseTime(dto.NextUpdateUtc, out var nextUpdateUtc);
        TryParseTime(dto.EolUtc, out var eolUtc);
        var snapshot = new RateSnapshot(dto.SourceId, dto.BaseCurrency, asOfUtc!.Value, nextUpdateUtc, eolUtc, fetchedUtc!.Value, rates);
        return snapshot.IsValid ? snapshot : null;
    }

    private static string FormatTime(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    private static bool TryParseTime(string? text, out DateTimeOffset? value)
    {
        value = null;
        if (text is null) return false;
        if (!DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)) return false;
        value = parsed;
        return true;
    }
}
