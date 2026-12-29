using System.Text.Json;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Infrastructure.Scryfall;
using MtgCardCollection.Tests.TestSupport;

namespace MtgCardCollection.Tests.Scryfall;

public class ScryfallPrintingMapperTests
{
    private static readonly DateTime Synced = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static Printing Map(string raw) =>
        ScryfallPrintingMapper.ToPrinting(JsonSerializer.Deserialize<ScryfallCardDto>(raw, ScryfallJson.Options)!, raw, Synced);

    [Fact]
    public void Maps_normal_card()
    {
        var raw = Fixtures.ListItem("search-prints-normal.json", 0);
        var printing = Map(raw);

        Assert.Equal("Asmoranomardicadaistinaculdacar", printing.Name);
        Assert.NotEqual(Guid.Empty, printing.ScryfallId);
        Assert.NotNull(printing.OracleId);
        Assert.False(string.IsNullOrEmpty(printing.SetCode));
        Assert.False(string.IsNullOrEmpty(printing.SetName));
        Assert.False(string.IsNullOrEmpty(printing.CollectorNumber));
        Assert.Equal("en", printing.Lang);
        Assert.NotEmpty(printing.Finishes);
        Assert.StartsWith("https://cards.scryfall.io/small/", printing.ImageSmallUri);
        Assert.StartsWith("https://cards.scryfall.io/normal/", printing.ImageNormalUri);
        Assert.StartsWith("https://scryfall.com/card/", printing.ScryfallUri);
        Assert.Equal(raw, printing.RawJson);
        Assert.Equal(Synced, printing.SyncedUtc);
    }

    [Fact]
    public void Maps_double_faced_card_from_faces()
    {
        var printing = Map(Fixtures.ListItem("search-prints-dfc.json", 0));

        Assert.Equal("Delver of Secrets // Insectile Aberration", printing.Name);
        Assert.NotNull(printing.OracleId);
        Assert.Equal("{U}", printing.ManaCost); // back face has no cost; front face's is used
        Assert.Contains(" // ", printing.TypeLine);
        Assert.Contains("/front/", printing.ImageSmallUri);
        Assert.Contains("/front/", printing.ImageNormalUri);
    }

    [Fact]
    public void Keeps_non_numeric_collector_number()
    {
        var printing = Map(Fixtures.Read("card-odd-collector-number.json"));

        Assert.Equal("Lightning Bolt", printing.Name);
        Assert.Equal("sld", printing.SetCode);
        Assert.Equal("1638★", printing.CollectorNumber);
        Assert.Equal([Finish.Foil], printing.Finishes);
    }

    [Fact]
    public void Parses_known_finishes_and_ignores_unknown()
    {
        Assert.Equal(
            [Finish.Nonfoil, Finish.Foil, Finish.Etched],
            ScryfallPrintingMapper.ParseFinishes(["nonfoil", "foil", "glossy", "etched"]));
    }
}
