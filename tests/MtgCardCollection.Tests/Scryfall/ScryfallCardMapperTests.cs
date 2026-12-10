using System.Text.Json;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Infrastructure.Scryfall;
using MtgCardCollection.Tests.TestSupport;

namespace MtgCardCollection.Tests.Scryfall;

public class ScryfallCardMapperTests
{
    private static readonly DateTime Synced = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static Card Map(string raw) =>
        ScryfallCardMapper.ToCard(JsonSerializer.Deserialize<ScryfallCardDto>(raw, ScryfallJson.Options)!, raw, Synced);

    [Fact]
    public void Maps_normal_card()
    {
        var raw = Fixtures.ListItem("search-prints-normal.json", 0);
        var card = Map(raw);

        Assert.Equal("Asmoranomardicadaistinaculdacar", card.Name);
        Assert.NotEqual(Guid.Empty, card.ScryfallId);
        Assert.NotNull(card.OracleId);
        Assert.False(string.IsNullOrEmpty(card.SetCode));
        Assert.False(string.IsNullOrEmpty(card.SetName));
        Assert.False(string.IsNullOrEmpty(card.CollectorNumber));
        Assert.Equal("en", card.Lang);
        Assert.NotEmpty(card.Finishes);
        Assert.StartsWith("https://cards.scryfall.io/small/", card.ImageSmallUri);
        Assert.StartsWith("https://cards.scryfall.io/normal/", card.ImageNormalUri);
        Assert.StartsWith("https://scryfall.com/card/", card.ScryfallUri);
        Assert.Equal(raw, card.RawJson);
        Assert.Equal(Synced, card.SyncedUtc);
    }

    [Fact]
    public void Maps_double_faced_card_from_faces()
    {
        var card = Map(Fixtures.ListItem("search-prints-dfc.json", 0));

        Assert.Equal("Delver of Secrets // Insectile Aberration", card.Name);
        Assert.NotNull(card.OracleId);
        Assert.Equal("{U}", card.ManaCost); // back face has no cost; front face's is used
        Assert.Contains(" // ", card.TypeLine);
        Assert.Contains("/front/", card.ImageSmallUri);
        Assert.Contains("/front/", card.ImageNormalUri);
    }

    [Fact]
    public void Keeps_non_numeric_collector_number()
    {
        var card = Map(Fixtures.Read("card-odd-collector-number.json"));

        Assert.Equal("Lightning Bolt", card.Name);
        Assert.Equal("sld", card.SetCode);
        Assert.Equal("1638★", card.CollectorNumber);
        Assert.Equal([Finish.Foil], card.Finishes);
    }

    [Fact]
    public void Parses_known_finishes_and_ignores_unknown()
    {
        Assert.Equal(
            [Finish.Nonfoil, Finish.Foil, Finish.Etched],
            ScryfallCardMapper.ParseFinishes(["nonfoil", "foil", "glossy", "etched"]));
    }
}
