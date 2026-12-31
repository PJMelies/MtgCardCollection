using System.Text.RegularExpressions;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Core.Decks;

/// <summary>Deck construction rules.</summary>
public static partial class DeckRules
{
    public const int MinMainDeck = 60;
    public const int MaxSideboard = 15;
    public const int MaxOfOneCard = 4;

    private static readonly string[] NumberWords =
        ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve"];

    /// <param name="mainCount">Cards in the main deck, including any that couldn't be identified.</param>
    /// <param name="cards">Each identified card and its quantity; a card may appear more than once.</param>
    /// <returns>Every problem, or nothing if the deck is legal.</returns>
    public static IReadOnlyList<string> Validate(
        DeckFormat format, int mainCount, int sideboardCount, IEnumerable<(Card Card, int Quantity)> cards)
    {
        var problems = new List<string>();
        if (mainCount < MinMainDeck)
        {
            problems.Add($"The main deck has {mainCount} cards; it needs at least {MinMainDeck}.");
        }

        if (sideboardCount > MaxSideboard)
        {
            problems.Add($"The sideboard has {sideboardCount} cards; the most allowed is {MaxSideboard}.");
        }

        foreach (var group in cards.GroupBy(c => c.Card.OracleId).OrderBy(g => g.First().Card.Name, StringComparer.Ordinal))
        {
            var card = group.First().Card;
            var quantity = group.Sum(c => c.Quantity);
            switch (card.LegalityIn(format))
            {
                case Legality.Banned:
                    problems.Add($"{card.Name} is banned in {format}.");
                    break;
                case Legality.NotLegal:
                    problems.Add($"{card.Name} isn't legal in {format}.");
                    break;
                case Legality.Restricted when quantity > 1:
                    problems.Add($"{card.Name} is restricted in {format}: 1 allowed, found {quantity}.");
                    break;
                case Legality.Legal when quantity > LimitFor(card):
                    problems.Add($"{card.Name}: {LimitFor(card)} allowed, found {quantity}.");
                    break;
            }
        }

        return problems;
    }

    private static int LimitFor(Card card)
    {
        // Supertypes come before the dash: "Basic Snow Land — Island".
        if (card.TypeLine?.Split('—')[0].Split(' ').Contains("Basic") == true)
        {
            return int.MaxValue;
        }

        var match = CopyAllowance().Match(card.OracleText ?? "");
        if (!match.Success)
        {
            return MaxOfOneCard;
        }

        var word = Array.IndexOf(NumberWords, match.Groups["limit"].Value.ToLowerInvariant());
        return word > 0 ? word : int.MaxValue;
    }

    [GeneratedRegex("A deck can have (any number of|up to (?<limit>[a-z]+)) cards named", RegexOptions.IgnoreCase)]
    private static partial Regex CopyAllowance();
}
