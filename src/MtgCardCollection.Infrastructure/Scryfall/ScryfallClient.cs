using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MtgCardCollection.Core.Decks;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Core.Scryfall;

namespace MtgCardCollection.Infrastructure.Scryfall;

/// <summary>
/// The only way the app talks to Scryfall. Headers and rate limiting are configured in
/// <see cref="DependencyInjection.AddInfrastructure"/>.
/// </summary>
internal sealed class ScryfallClient(
    HttpClient http,
    IMemoryCache cache,
    IOptions<ScryfallOptions> options,
    TimeProvider time,
    ILogger<ScryfallClient> logger) : IScryfallClient
{
    internal const int MinAutocompleteLength = 2;

    // unique=prints returns 175 cards per page; even the most reprinted cards fit in a handful of pages.
    private const int MaxSearchPages = 10;

    // The most identifiers /cards/collection accepts in one request.
    private const int CollectionBatchSize = 75;

    public async Task<IReadOnlyList<string>> AutocompleteAsync(string query, CancellationToken cancellationToken)
    {
        query = query.Trim();
        if (query.Length < MinAutocompleteLength)
        {
            return [];
        }

        var key = "scryfall:autocomplete:" + query.ToLowerInvariant();
        if (cache.TryGetValue(key, out IReadOnlyList<string>? cached) && cached is not null)
        {
            return cached;
        }

        var catalog = await GetAsync<ScryfallCatalogDto>($"cards/autocomplete?q={Uri.EscapeDataString(query)}", cancellationToken);
        IReadOnlyList<string> names = catalog?.Data ?? [];
        cache.Set(key, names, options.Value.ResponseCacheDuration);
        return names;
    }

    public async Task<IReadOnlyList<Printing>> SearchPrintingsAsync(string exactName, CancellationToken cancellationToken)
    {
        exactName = exactName.Trim();
        if (exactName.Length == 0)
        {
            return [];
        }

        var key = "scryfall:prints:" + exactName.ToLowerInvariant();
        if (!cache.TryGetValue(key, out CachedCards? cached) || cached is null)
        {
            cached = await FetchPrintingsAsync(exactName, cancellationToken);
            cache.Set(key, cached, options.Value.ResponseCacheDuration);
        }

        // Map on every call so callers get fresh entity instances they're free to attach or mutate.
        return [.. cached.Cards.Select(c => ScryfallPrintingMapper.ToPrinting(c.Dto, c.RawJson, cached.FetchedUtc))];
    }

    public async Task<Printing?> GetPrintingAsync(Guid scryfallId, CancellationToken cancellationToken)
    {
        using var response = await SendAsync($"cards/{scryfallId:D}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        var dto = Deserialize<ScryfallCardDto>(raw);
        return ScryfallPrintingMapper.ToPrinting(dto, raw, time.GetUtcNow().UtcDateTime);
    }

    public async Task<IReadOnlyDictionary<string, Card>> GetCardsByNameAsync(
        IReadOnlyCollection<string> names, CancellationToken cancellationToken)
    {
        var found = new Dictionary<string, Card>(StringComparer.OrdinalIgnoreCase);
        foreach (var batch in names.Distinct(StringComparer.OrdinalIgnoreCase).Chunk(CollectionBatchSize))
        {
            // Only a first face's name matches; "Fire // Ice" doesn't.
            var request = new ScryfallCollectionRequestDto(
                [.. batch.Select(n => new ScryfallIdentifierDto(CardNames.FrontFace(n)))]);
            using var response = await SendAsync(
                () => http.PostAsJsonAsync("cards/collection", request, ScryfallJson.Options, cancellationToken),
                cancellationToken);
            await EnsureSuccessAsync(response, cancellationToken);
            var result = Deserialize<ScryfallCollectionDto>(await response.Content.ReadAsStringAsync(cancellationToken));

            // Cards come back in the order asked for, with the misses listed separately. A card's name can differ
            // from the one asked for (accents, second face), so match them up by position.
            var missing = (result.NotFound ?? []).Select(i => i.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var matched = batch.Where(n => !missing.Contains(CardNames.FrontFace(n))).ToList();
            if (matched.Count != result.Data.Count)
            {
                throw new ScryfallException("Scryfall returned an unexpected response.");
            }

            var fetchedUtc = time.GetUtcNow().UtcDateTime;
            foreach (var (name, dto) in matched.Zip(result.Data))
            {
                found[name] = ScryfallCardMapper.ToCard(dto, fetchedUtc);
            }
        }

        return found;
    }

    private async Task<CachedCards> FetchPrintingsAsync(string exactName, CancellationToken cancellationToken)
    {
        var fetchedUtc = time.GetUtcNow().UtcDateTime;
        var cards = new List<CachedCard>();

        // Quotation marks inside a name (Kongming, "Sleeping Dragon") would end the quoted phrase early and match
        // nothing. Scryfall finds the card without them.
        var phrase = exactName.Replace("\"", "");
        var q = Uri.EscapeDataString($"!\"{phrase}\" game:paper");
        string? url = $"cards/search?q={q}&unique=prints&order=released";

        for (var page = 0; url is not null && page < MaxSearchPages; page++)
        {
            var list = await GetAsync<ScryfallListDto>(url, cancellationToken);
            if (list is null)
            {
                break; // 404 = no matches, which Scryfall reports as an error object.
            }

            foreach (var element in list.Data)
            {
                cards.Add(new CachedCard(element.Deserialize<ScryfallCardDto>(ScryfallJson.Options)!, element.GetRawText()));
            }

            url = list.HasMore ? list.NextPage : null;
        }

        if (url is not null)
        {
            logger.LogWarning("Stopped paging prints of {CardName} after {Pages} pages", exactName, MaxSearchPages);
        }

        return new CachedCards(cards, fetchedUtc);
    }

    /// <summary>GETs and deserializes <paramref name="url"/>; returns null on 404.</summary>
    private async Task<T?> GetAsync<T>(string url, CancellationToken cancellationToken)
        where T : class
    {
        using var response = await SendAsync(url, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response, cancellationToken);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        return Deserialize<T>(raw);
    }

    private Task<HttpResponseMessage> SendAsync(string url, CancellationToken cancellationToken) =>
        SendAsync(() => http.GetAsync(url, HttpCompletionOption.ResponseContentRead, cancellationToken), cancellationToken);

    private static async Task<HttpResponseMessage> SendAsync(
        Func<Task<HttpResponseMessage>> send, CancellationToken cancellationToken)
    {
        try
        {
            return await send();
        }
        catch (HttpRequestException ex)
        {
            throw new ScryfallException("Scryfall could not be reached.", innerException: ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ScryfallException("Scryfall took too long to answer.", innerException: ex);
        }
    }

    private async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string? details = null;
        try
        {
            var raw = await response.Content.ReadAsStringAsync(cancellationToken);
            details = JsonSerializer.Deserialize<ScryfallErrorDto>(raw, ScryfallJson.Options)?.Details;
        }
        catch (JsonException)
        {
            // Not an error object (e.g. a proxy error page); fall back to the status code.
        }

        logger.LogWarning(
            "Scryfall request {Path} failed with {StatusCode}: {Details}",
            response.RequestMessage?.RequestUri?.AbsolutePath,
            (int)response.StatusCode,
            details);
        throw new ScryfallException(details ?? $"Scryfall returned HTTP {(int)response.StatusCode}.", (int)response.StatusCode);
    }

    private static T Deserialize<T>(string raw)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(raw, ScryfallJson.Options)
                ?? throw new ScryfallException("Scryfall returned an empty response.");
        }
        catch (JsonException ex)
        {
            throw new ScryfallException("Scryfall returned an unexpected response.", innerException: ex);
        }
    }

    private sealed record CachedCard(ScryfallCardDto Dto, string RawJson);

    private sealed record CachedCards(List<CachedCard> Cards, DateTime FetchedUtc);
}
