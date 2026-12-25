using System.Net;
using System.Text;

namespace LocalTranslate.Tests;

internal sealed class FakeHub : HttpMessageHandler
{
    public Dictionary<string, string> Models { get; } = [];
    public Dictionary<string, byte[]> Files { get; } = [];
    public List<string> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        Requests.Add(path);
        var content = path.StartsWith("/api/models/", StringComparison.Ordinal)
            ? Models.TryGetValue(path["/api/models/".Length..], out var json) ? Encoding.UTF8.GetBytes(json) : null
            : Files.GetValueOrDefault(path);
        return Task.FromResult(content is null
            ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(content) });
    }
}
