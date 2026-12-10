using System.Net;
using System.Text;

namespace MtgCardCollection.Tests.TestSupport;

/// <summary>Serves canned responses by path + query and records every request. Never touches the network.</summary>
internal sealed class FakeHttpHandler : HttpMessageHandler
{
    private readonly Dictionary<string, (HttpStatusCode Status, string Body)> _routes = new(StringComparer.Ordinal);

    public List<HttpRequestMessage> Requests { get; } = [];

    public FakeHttpHandler Route(string pathAndQuery, HttpStatusCode status, string body)
    {
        _routes[pathAndQuery] = (status, body);
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        var key = request.RequestUri!.PathAndQuery;
        if (!_routes.TryGetValue(key, out var route))
        {
            throw new InvalidOperationException($"No fake route for {key}");
        }

        return Task.FromResult(new HttpResponseMessage(route.Status)
        {
            Content = new StringContent(route.Body, Encoding.UTF8, "application/json"),
            RequestMessage = request,
        });
    }
}
