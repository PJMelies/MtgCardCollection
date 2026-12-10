using MtgCardCollection.Infrastructure.Scryfall;
using MtgCardCollection.Tests.TestSupport;

namespace MtgCardCollection.Tests.Scryfall;

public class ScryfallRateLimiterTests
{
    private static readonly Uri Autocomplete = new("https://api.scryfall.com/cards/autocomplete?q=thal");
    private static readonly Uri Search = new("https://api.scryfall.com/cards/search?q=bolt");

    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero));

    [Fact]
    public void First_request_goes_immediately()
    {
        var limiter = new ScryfallRateLimiter(_time);

        Assert.Equal(TimeSpan.Zero, limiter.Reserve(Autocomplete));
    }

    [Fact]
    public void General_requests_are_spaced_100ms()
    {
        var limiter = new ScryfallRateLimiter(_time);

        limiter.Reserve(Autocomplete);
        Assert.Equal(TimeSpan.FromMilliseconds(100), limiter.Reserve(Autocomplete));
        Assert.Equal(TimeSpan.FromMilliseconds(200), limiter.Reserve(Autocomplete));
    }

    [Fact]
    public void Search_requests_are_spaced_500ms()
    {
        var limiter = new ScryfallRateLimiter(_time);

        limiter.Reserve(Search);
        Assert.Equal(TimeSpan.FromMilliseconds(500), limiter.Reserve(Search));

        // A general request isn't held up by the search-specific limit, only by the global one.
        Assert.Equal(TimeSpan.FromMilliseconds(600), limiter.Reserve(Autocomplete));
    }

    [Fact]
    public void Slots_free_up_as_time_passes()
    {
        var limiter = new ScryfallRateLimiter(_time);

        limiter.Reserve(Search);
        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(TimeSpan.Zero, limiter.Reserve(Search));
    }

    [Fact]
    public void Penalty_blocks_all_requests_for_30s_by_default()
    {
        var limiter = new ScryfallRateLimiter(_time);

        limiter.Penalize(retryAfter: null);

        Assert.Equal(TimeSpan.FromSeconds(30), limiter.Reserve(Autocomplete));
    }

    [Fact]
    public void Penalty_honors_retry_after()
    {
        var limiter = new ScryfallRateLimiter(_time);

        limiter.Penalize(TimeSpan.FromSeconds(45));

        Assert.Equal(TimeSpan.FromSeconds(45), limiter.Reserve(Search));
    }

    [Theory]
    [InlineData("https://api.scryfall.com/cards/search?q=x", true)]
    [InlineData("https://api.scryfall.com/cards/named?exact=x", true)]
    [InlineData("https://api.scryfall.com/cards/random", true)]
    [InlineData("https://api.scryfall.com/cards/collection", true)]
    [InlineData("https://api.scryfall.com/cards/autocomplete?q=x", false)]
    [InlineData("https://api.scryfall.com/cards/54199d7c-02f8-4ff0-9e43-e7bf66ef9715", false)]
    public void Classifies_strict_endpoints(string url, bool strict) =>
        Assert.Equal(strict, ScryfallRateLimiter.IsStrict(new Uri(url)));
}
