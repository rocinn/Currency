using System.Net;

namespace Currency.Core.Tests.TestSupport;

/// <summary>不联网的 HttpMessageHandler，按给定逻辑返回响应。</summary>
internal sealed class FakeHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

    public FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

    public FakeHandler(HttpStatusCode status, string content)
        : this(_ => new HttpResponseMessage(status) { Content = new StringContent(content) })
    {
    }

    public List<Uri> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        return Task.FromResult(_respond(request));
    }
}
