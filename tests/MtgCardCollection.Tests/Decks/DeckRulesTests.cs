using MtgCardCollection.Core.Decks;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Tests.Decks;

public class DeckRulesTests
{
    [Fact]
    public void Checks_deck_and_sideboard_sizes()
    {
        Assert.Empty(DeckRules.Validate(DeckFormat.Legacy, 60, 15, []));
        Assert.Empty(DeckRules.Validate(DeckFormat.Legacy, 100, 0, []));
        Assert.Equal(
            ["The main deck has 59 cards; it needs at least 60.", "The sideboard has 16 cards; the most allowed is 15."],
            DeckRules.Validate(DeckFormat.Legacy, 59, 16, []));
    }

    [Fact]
    public void Four_of_a_card_counts_every_entry_together()
    {
        var bolt = NewCard("Lightning Bolt");

        Assert.Empty(Validate(DeckFormat.Legacy, (bolt, 4)));
        Assert.Equal(["Lightning Bolt: 4 allowed, found 5."], Validate(DeckFormat.Legacy, (bolt, 3), (bolt, 2)));
    }

    [Theory]
    [InlineData("Basic Snow Land — Island", null, 30)]
    [InlineData("Creature — Rat", "A deck can have any number of cards named Relentless Rats.", 30)]
    [InlineData("Creature — Dwarf", "A deck can have up to seven cards named Seven Dwarves.", 7)]
    public void Some_cards_allow_more_than_four(string typeLine, string? oracleText, int quantity)
    {
        var card = NewCard("Card", typeLine: typeLine, oracleText: oracleText);

        Assert.Empty(Validate(DeckFormat.Vintage, (card, quantity)));
        Assert.Equal(quantity == 7 ? 1 : 0, Validate(DeckFormat.Vintage, (card, quantity + 1)).Count);
    }

    [Fact]
    public void Applies_the_formats_own_legality()
    {
        var card = NewCard("Mana Crypt", vintage: Legality.Restricted, legacy: Legality.Banned, premodern: Legality.NotLegal);

        Assert.Empty(Validate(DeckFormat.Vintage, (card, 1)));
        Assert.Equal(
            ["Mana Crypt is restricted in Vintage: 1 allowed, found 2."], Validate(DeckFormat.Vintage, (card, 1), (card, 1)));
        Assert.Equal(["Mana Crypt is banned in Legacy."], Validate(DeckFormat.Legacy, (card, 1)));
        Assert.Equal(["Mana Crypt isn't legal in Premodern."], Validate(DeckFormat.Premodern, (card, 1)));
    }

    private static IReadOnlyList<string> Validate(DeckFormat format, params (Card, int)[] cards) =>
        DeckRules.Validate(format, 60, 0, cards);

    private static Card NewCard(
        string name,
        string typeLine = "Instant",
        string? oracleText = null,
        Legality vintage = Legality.Legal,
        Legality legacy = Legality.Legal,
        Legality premodern = Legality.Legal) => new()
        {
            OracleId = Guid.NewGuid(),
            Name = name,
            FrontName = name,
            TypeLine = typeLine,
            OracleText = oracleText,
            VintageLegality = vintage,
            LegacyLegality = legacy,
            PremodernLegality = premodern,
        };
}
