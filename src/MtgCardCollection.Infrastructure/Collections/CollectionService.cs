using System.Linq.Expressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MtgCardCollection.Core.Collections;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Infrastructure.Persistence;

namespace MtgCardCollection.Infrastructure.Collections;

internal sealed class CollectionService(IDbContextFactory<AppDbContext> dbFactory, TimeProvider time) : ICollectionService
{
    private const int DuplicateKeyError = 2627;

    public async Task<CollectionPage> GetPageAsync(int userId, CollectionQuery query, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var entries = db.CollectionEntries.AsNoTracking().Where(e => e.UserId == userId);

        var filter = query.Filter?.Trim();
        if (!string.IsNullOrEmpty(filter))
        {
            entries = entries.Where(e =>
                e.Printing.Name.Contains(filter)
                || e.Printing.SetName.Contains(filter)
                || e.Printing.SetCode == filter);
        }

        var totals = await entries
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Entries = g.Count(),
                Copies = g.Sum(e => e.Quantity),
                Printings = g.Select(e => e.ScryfallId).Distinct().Count(),
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (totals is null)
        {
            return new CollectionPage([], 0, 0, 0);
        }

        var rows = await Sort(entries, query.Sort, query.Descending)
            .Skip(query.Skip)
            .Take(query.Take)
            .Select(e => new CollectionRow(
                e.Id,
                e.Printing.Name,
                e.Printing.SetCode,
                e.Printing.SetName,
                e.Printing.CollectorNumber,
                e.Printing.ImageSmallUri,
                e.Printing.Lang,
                e.Printing.Finishes,
                e.Finish,
                e.Condition,
                e.Language,
                e.Quantity,
                e.CreatedUtc))
            .ToListAsync(cancellationToken);

        return new CollectionPage(rows, totals.Entries, totals.Copies, totals.Printings);
    }

    public async Task<int> AddAsync(
        int userId, Printing printing, EntryDetails details, int quantity, CancellationToken cancellationToken)
    {
        if (quantity < 1)
        {
            throw new CollectionException("Quantity must be at least 1.");
        }

        Validate(printing, details);
        await StorePrintingAsync(printing, cancellationToken);

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockCollectionAsync(db, userId, cancellationToken);

        var now = time.GetUtcNow().UtcDateTime;
        var entry = await FindAsync(db, userId, printing.ScryfallId, details, cancellationToken);
        if (entry is null)
        {
            entry = NewEntry(userId, printing.ScryfallId, details, quantity, now);
            db.CollectionEntries.Add(entry);
        }
        else
        {
            entry.Quantity += quantity;
            entry.UpdatedUtc = now;
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return entry.Quantity;
    }

    public async Task ChangeQuantityAsync(int userId, int entryId, int delta, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockCollectionAsync(db, userId, cancellationToken);

        var entry = await GetAsync(db, userId, entryId, cancellationToken);
        TakeOrAdd(db, entry, delta, time.GetUtcNow().UtcDateTime);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<EditResult> EditAsync(
        int userId, int entryId, EntryDetails details, int copies, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockCollectionAsync(db, userId, cancellationToken);

        var entry = await GetAsync(db, userId, entryId, cancellationToken);
        Validate(entry.Printing, details);
        if (copies < 1 || copies > entry.Quantity)
        {
            throw new CollectionException($"Choose between 1 and {entry.Quantity} copies to change.");
        }

        if (details == new EntryDetails(entry.Finish, entry.Condition, entry.Language))
        {
            return new EditResult(Merged: false, entry.Quantity);
        }

        var now = time.GetUtcNow().UtcDateTime;
        var target = await FindAsync(db, userId, entry.ScryfallId, details, cancellationToken);
        var merged = target is not null;
        if (target is not null)
        {
            target.Quantity += copies;
            target.UpdatedUtc = now;
            TakeOrAdd(db, entry, -copies, now);
        }
        else if (copies == entry.Quantity)
        {
            target = entry;
            entry.Finish = details.Finish;
            entry.Condition = details.Condition;
            entry.Language = details.Language;
            entry.UpdatedUtc = now;
        }
        else
        {
            target = NewEntry(userId, entry.ScryfallId, details, copies, now);
            db.CollectionEntries.Add(target);
            TakeOrAdd(db, entry, -copies, now);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new EditResult(merged, target.Quantity);
    }

    public async Task RemoveAsync(int userId, int entryId, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.CollectionEntries
            .Where(e => e.UserId == userId && e.Id == entryId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static IOrderedQueryable<CollectionEntry> Sort(
        IQueryable<CollectionEntry> entries, CollectionSort sort, bool descending)
    {
        // Within the chosen sort, ties always run in binder order; the id makes paging stable.
        switch (sort)
        {
            case CollectionSort.Added:
                return descending
                    ? entries.OrderByDescending(e => e.CreatedUtc).ThenByDescending(e => e.Id)
                    : entries.OrderBy(e => e.CreatedUtc).ThenBy(e => e.Id);
            case CollectionSort.Name:
                return ThenBinderOrder(descending
                    ? entries.OrderByDescending(e => e.Printing.Name)
                    : entries.OrderBy(e => e.Printing.Name));
            case CollectionSort.Set:
                return ThenBinderOrder(descending
                    ? entries.OrderByDescending(e => e.Printing.SetName)
                    : entries.OrderBy(e => e.Printing.SetName));
            case CollectionSort.Condition:
                // Stored as text, so rank it explicitly.
                Expression<Func<CollectionEntry, int>> rank = e =>
                    e.Condition == Condition.NM ? 0
                    : e.Condition == Condition.LP ? 1
                    : e.Condition == Condition.MP ? 2
                    : e.Condition == Condition.HP ? 3
                    : 4;
                return ThenBinderOrder(descending ? entries.OrderByDescending(rank) : entries.OrderBy(rank));
            case CollectionSort.Quantity:
                return ThenBinderOrder(descending
                    ? entries.OrderByDescending(e => e.Quantity)
                    : entries.OrderBy(e => e.Quantity));
            default:
                throw new ArgumentOutOfRangeException(nameof(sort), sort, null);
        }
    }

    private static IOrderedQueryable<CollectionEntry> ThenBinderOrder(IOrderedQueryable<CollectionEntry> entries) =>
        entries
            .ThenBy(e => e.Printing.SetName)
            .ThenBy(e => e.Printing.CollectorNumberSort)
            .ThenBy(e => e.Printing.CollectorNumber)
            .ThenBy(e => e.Id);

    /// <summary>Inserts the printing, or updates the stored one if this data is newer.</summary>
    private async Task StorePrintingAsync(Printing printing, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var stored = await db.Printings.SingleOrDefaultAsync(p => p.ScryfallId == printing.ScryfallId, cancellationToken);
        if (stored is null)
        {
            db.Printings.Add(printing);
        }
        else if (printing.SyncedUtc > stored.SyncedUtc)
        {
            db.Entry(stored).CurrentValues.SetValues(printing);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: DuplicateKeyError })
        {
            // Another user stored the same printing a moment ago, so it's there and current.
        }
    }

    /// <summary>
    /// Makes changes to one user's collection run one at a time until the transaction ends, so that two open tabs
    /// can't lose an update or both insert the same combination.
    /// </summary>
    private static async Task LockCollectionAsync(AppDbContext db, int userId, CancellationToken cancellationToken) =>
        await db.Database
            .SqlQuery<int>($"SELECT Id AS Value FROM AppUsers WITH (UPDLOCK) WHERE Id = {userId}")
            .SingleAsync(cancellationToken);

    private static async Task<CollectionEntry> GetAsync(
        AppDbContext db, int userId, int entryId, CancellationToken cancellationToken) =>
        await db.CollectionEntries
            .Include(e => e.Printing)
            .SingleOrDefaultAsync(e => e.UserId == userId && e.Id == entryId, cancellationToken)
        ?? throw new CollectionException("That entry is no longer in your collection.");

    private static Task<CollectionEntry?> FindAsync(
        AppDbContext db, int userId, Guid scryfallId, EntryDetails details, CancellationToken cancellationToken) =>
        db.CollectionEntries.SingleOrDefaultAsync(
            e => e.UserId == userId
                && e.ScryfallId == scryfallId
                && e.Finish == details.Finish
                && e.Condition == details.Condition
                && e.Language == details.Language,
            cancellationToken);

    private static CollectionEntry NewEntry(int userId, Guid scryfallId, EntryDetails details, int quantity, DateTime now) => new()
    {
        UserId = userId,
        ScryfallId = scryfallId,
        Finish = details.Finish,
        Condition = details.Condition,
        Language = details.Language,
        Quantity = quantity,
        CreatedUtc = now,
        UpdatedUtc = now,
    };

    private static void TakeOrAdd(AppDbContext db, CollectionEntry entry, int delta, DateTime now)
    {
        if (entry.Quantity + delta <= 0)
        {
            db.CollectionEntries.Remove(entry);
            return;
        }

        entry.Quantity += delta;
        entry.UpdatedUtc = now;
    }

    private static void Validate(Printing printing, EntryDetails details)
    {
        if (!printing.Finishes.Contains(details.Finish))
        {
            throw new CollectionException($"This printing doesn't come in {details.Finish.ToString().ToLowerInvariant()}.");
        }

        if (!Enum.IsDefined(details.Condition))
        {
            throw new CollectionException("Choose a valid condition.");
        }

        if (!CardLanguages.For(printing.Lang).Contains(details.Language))
        {
            throw new CollectionException("Choose a valid language.");
        }
    }
}
