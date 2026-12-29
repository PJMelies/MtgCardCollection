using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Core.Collections;

public enum CollectionSort
{
    Added,
    Name,

    /// <summary>By set name, then in binder order within the set.</summary>
    Set,

    /// <summary>From near mint to damaged.</summary>
    Condition,
    Quantity,
}

/// <param name="Filter">Part of the card name, part of the set name, or the exact set code.</param>
public sealed record CollectionQuery(string? Filter, CollectionSort Sort, bool Descending, int Skip, int Take);

/// <summary>One page of entries, with totals for everything that matches the filter.</summary>
public sealed record CollectionPage(IReadOnlyList<CollectionRow> Rows, int EntryCount, int CopyCount, int PrintingCount);

public sealed record CollectionRow(
    int EntryId,
    string Name,
    string SetCode,
    string SetName,
    string CollectorNumber,
    string? ImageSmallUri,
    string PrintingLanguage,
    IReadOnlyList<Finish> AvailableFinishes,
    Finish Finish,
    Condition Condition,
    string Language,
    int Quantity,
    DateTime AddedUtc);

/// <summary>What distinguishes copies of the same printing.</summary>
public sealed record EntryDetails(Finish Finish, Condition Condition, string Language);

/// <param name="Merged">Whether the copies joined an entry that already existed.</param>
/// <param name="Quantity">Quantity of the entry the copies ended up in.</param>
public sealed record EditResult(bool Merged, int Quantity);

/// <summary>A collection change that can't be made. The message is suitable for showing to the user.</summary>
public sealed class CollectionException(string message) : Exception(message);
