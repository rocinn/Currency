namespace Currency.Presentation.Tests.TestSupport;

/// <summary>可以拨动的时钟。</summary>
internal sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;

    public void Advance(TimeSpan by) => now += by;
}
