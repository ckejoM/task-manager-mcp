using System.Net;

namespace TaskManagerMcp.Server.Tests;

internal sealed class FakeHttpHandler(HttpStatusCode status = HttpStatusCode.OK, string? content = null) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);

        var response = new HttpResponseMessage(status);

        if (content is not null)
            response.Content = new StringContent(content);

        return Task.FromResult(response);
    }
}
