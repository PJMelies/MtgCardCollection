namespace MtgCardCollection.Infrastructure.Scryfall;

public sealed class ScryfallOptions
{
    public const string SectionName = "Scryfall";

    /// <summary>Sent on every request, e.g. <c>MtgCardCollection/0.1</c>. Scryfall requires an accurate app name.</summary>
    public string UserAgent { get; set; } = "";

    public Uri BaseAddress { get; set; } = new("https://api.scryfall.com/");

    /// <summary>How long autocomplete and search responses stay in memory.</summary>
    public TimeSpan ResponseCacheDuration { get; set; } = TimeSpan.FromMinutes(10);
}
