using System.Net;

namespace SkipSim.ServiceTests.Infrastructure;

/// <summary>
///     Turns down the first write to History with 400 — a failure the resilience handler doesn't retry,
///     so the whole teacher request fails and only a new request can finish the job.
/// </summary>
internal sealed class RejectFirstWrite(HttpMessageHandler inner) : DelegatingHandler(inner)
{
    private bool _rejected;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Put || _rejected)
            return base.SendAsync(request, cancellationToken);

        _rejected = true;
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest));
    }
}
