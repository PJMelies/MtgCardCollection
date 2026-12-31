using MtgCardCollection.Core.Decks;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Tests.Decks;

public class DeckListParserTests
{
    [Fact]
    public void Reads_a_real_mtgo_export()
    {
        var list = DeckListParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "SampleDeck.txt")));

        Assert.Empty(list.Problems);
        Assert.Equal(60, list.CountOf(DeckSection.Main));
        Assert.Equal(15, list.CountOf(DeckSection.Sideboard));
        Assert.Contains(list.Lines, l => l is { Name: "Vault 21: House Gambit", Quantity: 2, Section: DeckSection.Main });
        Assert.Contains(list.Lines, l => l is { Name: "Abeyance", Quantity: 3, Section: DeckSection.Sideboard });
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("SIDEBOARD:\n")]
    [InlineData("sideboard\n")]
    [InlineData("Sb:\n")]
    [InlineData("sb\n")]
    [InlineData("\nSIDEBOARD:\n")]
    public void Recognizes_each_sideboard_delimiter(string delimiter)
    {
        var list = DeckListParser.Parse($"\uFEFF\n4 Plains\r\n{delimiter}2 Island\n\n1 Swamp\n");

        Assert.Empty(list.Problems);
        Assert.Equal(
            [DeckSection.Main, DeckSection.Sideboard, DeckSection.Sideboard], list.Lines.Select(l => l.Section));
    }

    [Theory]
    [InlineData("SB: 2 Island")]
    [InlineData("sb 2 Island")]
    public void A_prefix_puts_one_card_in_the_sideboard(string line)
    {
        var list = DeckListParser.Parse($"{line}\n4 Plains");

        Assert.Equal([DeckSection.Sideboard, DeckSection.Main], list.Lines.Select(l => l.Section));
        Assert.Equal(("Island", 2), (list.Lines[0].Name, list.Lines[0].Quantity));
    }

    [Fact]
    public void Reports_unreadable_lines_by_number()
    {
        var list = DeckListParser.Parse("4 Plains\nIsland\n0 Swamp\n9999 Forest");

        Assert.Equal(
            ["Line 2: can't read \"Island\".", "Line 3: can't read \"0 Swamp\".", "Line 4: can't read \"9999 Forest\"."],
            list.Problems);
    }

    [Theory]
    [InlineData("Fire // Ice", "Fire")]
    [InlineData("Fire/Ice", "Fire")]
    [InlineData("Fire", "Fire")]
    [InlineData("SP//dr, Piloted by Peni", "SP//dr, Piloted by Peni")]
    public void Front_face_name(string name, string expected) => Assert.Equal(expected, CardNames.FrontFace(name));
}
