using System.Net;
using Microsoft.Extensions.Logging;

namespace MtgCardCollection.Infrastructure.Scryfall;

/// <summary>Spaces requests through the shared <see cref="ScryfallRateLimiter"/> and backs off on 429.</summary>
internal sealed class ScryfallRateLimitHandler(
    ScryfallRateLimiter limiter,
    TimeProvider time,
    ILogger<ScryfallRateLimitHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var wait = limiter.Reserve(request.RequestUri!);
        if (wait > TimeSpan.Zero)
        {
            await Task.Delay(wait, time, cancellationToken);
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            var retryAfter = response.Headers.RetryAfter?.Delta
                ?? (response.Headers.RetryAfter?.Date is { } date ? date - time.GetUtcNow() : null);
            limiter.Penalize(retryAfter);
            logger.LogWarning(
                "Scryfall returned 429 for {Path}; pausing all Scryfall requests for {RetryAfter}",
                request.RequestUri?.AbsolutePath,
                retryAfter ?? ScryfallRateLimiter.DefaultPenalty);
        }

        return response;
    }
}
