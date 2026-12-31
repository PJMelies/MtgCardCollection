using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Core.Scryfall;

public interface IScryfallClient
{
    /// <summary>Up to 20 English card names. Returns empty for queries shorter than 2 characters.</summary>
    Task<IReadOnlyList<string>> AutocompleteAsync(string query, CancellationToken cancellationToken);

    /// <summary>Every paper printing of the card with exactly this name, newest first. Returns empty when nothing matches.</summary>
    Task<IReadOnlyList<Printing>> SearchPrintingsAsync(string exactName, CancellationToken cancellationToken);

    /// <summary>One printing by Scryfall id, or null if it doesn't exist.</summary>
    Task<Printing?> GetPrintingAsync(Guid scryfallId, CancellationToken cancellationToken);

    /// <summary>
    /// Looks cards up by the name of their first face, ignoring case. The result is keyed by the names asked for;
    /// names that match no card are absent.
    /// </summary>
    Task<IReadOnlyDictionary<string, Card>> GetCardsByNameAsync(
        IReadOnlyCollection<string> names, CancellationToken cancellationToken);
}
