namespace MtgCardCollection.Infrastructure.Scryfall;

/// <summary>
/// App-wide request scheduler for api.scryfall.com (register as a singleton). Per https://scryfall.com/docs/api/rate-limits:
/// 10 req/s in general, 2 req/s for /cards/search, /cards/named, /cards/random and /cards/collection, and a 429
/// locks the client out for 30 seconds.
/// </summary>
internal sealed class ScryfallRateLimiter(TimeProvider time)
{
    internal static readonly TimeSpan GeneralInterval = TimeSpan.FromMilliseconds(100);
    internal static readonly TimeSpan StrictInterval = TimeSpan.FromMilliseconds(500);
    internal static readonly TimeSpan DefaultPenalty = TimeSpan.FromSeconds(30);

    private static readonly string[] StrictPaths = ["/cards/search", "/cards/named", "/cards/random", "/cards/collection"];

    private readonly Lock _gate = new();
    private DateTimeOffset _nextAny = DateTimeOffset.MinValue;
    private DateTimeOffset _nextStrict = DateTimeOffset.MinValue;
    private DateTimeOffset _blockedUntil = DateTimeOffset.MinValue;

    /// <summary>Reserves the next free slot for <paramref name="requestUri"/> and returns how long to wait for it.</summary>
    public TimeSpan Reserve(Uri requestUri)
    {
        var strict = IsStrict(requestUri);
        lock (_gate)
        {
            var now = time.GetUtcNow();
            var slot = Max(Max(now, _nextAny), _blockedUntil);
            if (strict)
            {
                slot = Max(slot, _nextStrict);
                _nextStrict = slot + StrictInterval;
            }

            _nextAny = slot + GeneralInterval;
            return slot - now;
        }
    }

    /// <summary>Stops all requests for <paramref name="retryAfter"/> (default 30 s) after a 429.</summary>
    public void Penalize(TimeSpan? retryAfter)
    {
        lock (_gate)
        {
            var until = time.GetUtcNow() + (retryAfter is { } r && r > TimeSpan.Zero ? r : DefaultPenalty);
            _blockedUntil = Max(_blockedUntil, until);
        }
    }

    internal static bool IsStrict(Uri requestUri)
    {
        var path = requestUri.IsAbsoluteUri ? requestUri.AbsolutePath : "/" + requestUri.OriginalString.TrimStart('/');
        return StrictPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }

    private static DateTimeOffset Max(DateTimeOffset a, DateTimeOffset b) => a > b ? a : b;
}
