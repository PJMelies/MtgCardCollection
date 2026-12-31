using System.Net;
using Microsoft.Extensions.DependencyInjection;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Core.Scryfall;
using MtgCardCollection.Infrastructure;
using MtgCardCollection.Tests.TestSupport;

namespace MtgCardCollection.Tests.Scryfall;

public sealed class ScryfallClientTests : IDisposable
{
    private const string PrintsNormal = "/cards/search?q=%21%22Asmoranomardicadaistinaculdacar%22%20game%3Apaper&unique=prints&order=released";
    private const string PrintsMissing = "/cards/search?q=%21%22Not%20A%20Card%22%20game%3Apaper&unique=prints&order=released";

    private readonly FakeHttpHandler _http = new();
    private readonly ServiceProvider _services;

    public ScryfallClientTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure("Server=unused", o => o.UserAgent = "MtgCardCollection.Tests/1.0");
        services.AddHttpClient<IScryfallClient, Infrastructure.Scryfall.ScryfallClient>()
            .ConfigurePrimaryHttpMessageHandler(() => _http);
        _services = services.BuildServiceProvider();
    }

    private IScryfallClient Client => _services.GetRequiredService<IScryfallClient>();

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task Sends_required_headers()
    {
        _http.Route("/cards/autocomplete?q=thal", HttpStatusCode.OK, Fixtures.Read("autocomplete-thal.json"));

        await Client.AutocompleteAsync("thal", CancellationToken.None);

        var request = Assert.Single(_http.Requests);
        Assert.Equal("https", request.RequestUri!.Scheme);
        Assert.Equal("api.scryfall.com", request.RequestUri.Host);
        Assert.Equal("MtgCardCollection.Tests/1.0", request.Headers.UserAgent.ToString());
        Assert.Equal("application/json; q=0.9, */*; q=0.8", request.Headers.Accept.ToString());
    }

    [Fact]
    public async Task Autocomplete_returns_names_and_caches()
    {
        _http.Route("/cards/autocomplete?q=thal", HttpStatusCode.OK, Fixtures.Read("autocomplete-thal.json"));

        var first = await Client.AutocompleteAsync("thal", CancellationToken.None);
        var second = await Client.AutocompleteAsync("THAL ", CancellationToken.None);

        Assert.Equal(20, first.Count);
        Assert.Contains("Thalia, Heretic Cathar", first);
        Assert.Equal(first, second);
        Assert.Single(_http.Requests);
    }

    [Theory]
    [InlineData("")]
    [InlineData("t")]
    [InlineData(" t ")]
    public async Task Autocomplete_skips_short_queries(string query)
    {
        var names = await Client.AutocompleteAsync(query, CancellationToken.None);

        Assert.Empty(names);
        Assert.Empty(_http.Requests);
    }

    [Fact]
    public async Task SearchPrints_returns_every_printing()
    {
        _http.Route(PrintsNormal, HttpStatusCode.OK, Fixtures.Read("search-prints-normal.json"));

        var printings = await Client.SearchPrintingsAsync("Asmoranomardicadaistinaculdacar", CancellationToken.None);

        Assert.Equal(6, printings.Count);
        Assert.All(printings, c => Assert.Equal("Asmoranomardicadaistinaculdacar", c.Name));
        Assert.Equal(printings.Count, printings.Select(c => c.ScryfallId).Distinct().Count());
    }

    [Fact]
    public async Task SearchPrints_drops_quotation_marks_inside_the_name()
    {
        _http.Route(
            "/cards/search?q=%21%22Kongming%2C%20Sleeping%20Dragon%22%20game%3Apaper&unique=prints&order=released",
            HttpStatusCode.OK,
            Fixtures.Read("search-prints-normal.json"));

        var printings = await Client.SearchPrintingsAsync("Kongming, \"Sleeping Dragon\"", CancellationToken.None);

        Assert.NotEmpty(printings);
    }

    [Fact]
    public async Task SearchPrints_treats_404_as_empty()
    {
        _http.Route(PrintsMissing, HttpStatusCode.NotFound, Fixtures.Read("search-empty-404.json"));

        var printings = await Client.SearchPrintingsAsync("Not A Card", CancellationToken.None);

        Assert.Empty(printings);
    }

    [Fact]
    public async Task Other_errors_throw_ScryfallException()
    {
        _http.Route(PrintsMissing, HttpStatusCode.BadRequest,
            """{"object":"error","code":"bad_request","status":400,"details":"All of your terms were ignored."}""");

        var ex = await Assert.ThrowsAsync<ScryfallException>(
            () => Client.SearchPrintingsAsync("Not A Card", CancellationToken.None));

        Assert.Equal(400, ex.StatusCode);
        Assert.Equal("All of your terms were ignored.", ex.Message);
    }

    [Fact]
    public async Task Looks_cards_up_by_front_face_and_keys_them_by_the_names_asked_for()
    {
        _http.Route("/cards/collection", HttpStatusCode.OK, Fixtures.Read("collection-named.json"));

        var cards = await Client.GetCardsByNameAsync(
            ["Fire/Ice", "Delver of Secrets", "Not A Real Card Xyz", "Seven Dwarves", "Relentless Rats", "Nazgul", "Lim-Dul's Vault"],
            CancellationToken.None);

        var request = Assert.Single(_http.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(6, cards.Count);
        Assert.False(cards.ContainsKey("Not A Real Card Xyz"));
        Assert.Equal("Fire // Ice", cards["Fire/Ice"].Name);
        Assert.Equal("Lim-D\u00fbl's Vault", cards["Lim-Dul's Vault"].Name);

        var delver = cards["Delver of Secrets"];
        Assert.Equal("Delver of Secrets", delver.FrontName);
        Assert.StartsWith("Creature", delver.TypeLine);
        Assert.False(string.IsNullOrEmpty(delver.OracleText));
        Assert.Equal(Legality.Legal, delver.LegacyLegality);
    }

    [Fact]
    public async Task Card_lookups_go_in_batches_of_75()
    {
        var names = Enumerable.Range(1, 80).Select(i => $"Card {i}").ToList();
        var notFound = string.Join(',', names.Select(n => $$"""{"name":"{{n}}"}"""));
        _http.Route("/cards/collection", HttpStatusCode.OK, $$"""{"object":"list","not_found":[{{notFound}}],"data":[]}""");

        Assert.Empty(await Client.GetCardsByNameAsync(names, CancellationToken.None));

        Assert.Equal(2, _http.Requests.Count);
    }
}
