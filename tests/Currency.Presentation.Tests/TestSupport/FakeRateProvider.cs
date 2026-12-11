using Currency.Core.Exchange;

namespace Currency.Presentation.Tests.TestSupport;

/// <summary>按入队顺序给出结果的可脚本化汇率来源。</summary>
internal sealed class FakeRateProvider(string id) : IRateProvider
{
    private readonly Queue<Func<CancellationToken, Task<RateSnapshot>>> _steps = [];

    public string Id { get; } = id;

    public int Calls { get; private set; }

    public void EnqueueSnapshot(RateSnapshot snapshot) => _steps.Enqueue(_ => Task.FromResult(snapshot));

    public void EnqueueError(RateProviderException exception) =>
        _steps.Enqueue(_ => Task.FromException<RateSnapshot>(exception));

    public Task<RateSnapshot> GetLatestAsync(string baseCurrency, CancellationToken cancellationToken)
    {
        Calls++;
        return _steps.Count > 0
            ? _steps.Dequeue()(cancellationToken)
            : Task.FromException<RateSnapshot>(
                new RateProviderException(Id, RateProviderErrorKind.Network, "没有预设的响应，按断网处理"));
    }
}
