using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Core.Collections;

/// <summary>
/// One user's collection. <c>userId</c> must come from the auth cookie; an entry id belonging to another user is
/// treated as missing.
/// </summary>
public interface ICollectionService
{
    Task<CollectionPage> GetPageAsync(int userId, CollectionQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// Stores or refreshes <paramref name="printing"/> and adds copies of it, increasing the quantity if the same
    /// combination is already in the collection.
    /// </summary>
    /// <returns>The entry's quantity after adding.</returns>
    /// <exception cref="CollectionException">The finish, language or quantity isn't valid.</exception>
    Task<int> AddAsync(int userId, Printing printing, EntryDetails details, int quantity, CancellationToken cancellationToken);

    /// <summary>Adds <paramref name="delta"/> copies (negative to take away). The entry is deleted when none are left.</summary>
    /// <exception cref="CollectionException">The entry doesn't exist.</exception>
    Task ChangeQuantityAsync(int userId, int entryId, int delta, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the details of <paramref name="copies"/> copies of an entry. Changing only some of them splits the
    /// entry, and a result that matches another entry is merged into it.
    /// </summary>
    /// <exception cref="CollectionException">The entry doesn't exist, or the new details aren't valid.</exception>
    Task<EditResult> EditAsync(int userId, int entryId, EntryDetails details, int copies, CancellationToken cancellationToken);

    /// <summary>Deletes the entry. Does nothing if it's already gone.</summary>
    Task RemoveAsync(int userId, int entryId, CancellationToken cancellationToken);
}
