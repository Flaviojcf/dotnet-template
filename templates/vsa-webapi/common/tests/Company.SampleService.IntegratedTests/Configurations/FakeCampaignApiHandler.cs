using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;

namespace Company.SampleService.IntegratedTests.Configurations;

/// <summary>Stands in for the downstream Campaign API and records what the service sent.</summary>
public sealed class FakeCampaignApiHandler : HttpMessageHandler
{
    private readonly ConcurrentQueue<HttpRequestMessage> _requests = new();

    public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;

    public bool Eligible { get; set; } = true;

    public IReadOnlyCollection<HttpRequestMessage> Requests => _requests;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        _requests.Enqueue(request);

        if (StatusCode != HttpStatusCode.OK)
        {
            return Task.FromResult(new HttpResponseMessage(StatusCode) { Content = JsonContent.Create(new { message = "Controlled failure" }) });
        }

        var segments = request.RequestUri!.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

        var body = new
        {
            CampaignId = Guid.Parse(segments[3]),
            DonorDocument = "from-campaign-api",
            Amount = 10m,
            Eligible,
            Reason = Eligible ? null : "Campaign closed"
        };

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) });
    }
}
