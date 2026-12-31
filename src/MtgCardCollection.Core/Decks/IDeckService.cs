using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Core.Decks;

/// <summary>
/// One user's decks. <c>userId</c> must come from the auth cookie; a deck id belonging to another user is treated as
/// missing.
/// </summary>
public interface IDeckService
{
    public const int MaxNameLength = 100;

    Task<IReadOnlyList<DeckSummary>> ListAsync(int userId, CancellationToken cancellationToken);

    Task<DeckDetail?> GetAsync(int userId, int deckId, CancellationToken cancellationToken);

    /// <summary>Saves the deck only if everything in <paramref name="deckList"/> is readable, known and legal.</summary>
    /// <exception cref="Scryfall.ScryfallException">Card data couldn't be fetched.</exception>
    Task<UploadResult> UploadAsync(
        int userId, string name, DeckFormat format, string deckList, CancellationToken cancellationToken);

    /// <exception cref="DeckException">The deck doesn't exist, or the name is missing, too long or taken.</exception>
    Task RenameAsync(int userId, int deckId, string name, CancellationToken cancellationToken);

    /// <summary>Does nothing if the deck is already gone.</summary>
    Task DeleteAsync(int userId, int deckId, CancellationToken cancellationToken);

    /// <summary>Checks the deck against current card data and saves the result.</summary>
    /// <exception cref="DeckException">The deck doesn't exist.</exception>
    /// <exception cref="Scryfall.ScryfallException">Card data couldn't be refreshed.</exception>
    Task CheckLegalityAsync(int userId, int deckId, CancellationToken cancellationToken);
}
