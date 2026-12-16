using System.Net;

namespace Company.SampleService.IntegratedTests.Configurations;

/// <summary>Primary handler of the HttpClients under test: answers without leaving the process.</summary>
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;

    public string Content { get; set; } = string.Empty;

    public List<Uri?> RequestedUris { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestedUris.Add(request.RequestUri);

        var response = new HttpResponseMessage(StatusCode)
        {
            Content = new StringContent(Content),
            RequestMessage = request
        };

        return Task.FromResult(response);
    }
}
