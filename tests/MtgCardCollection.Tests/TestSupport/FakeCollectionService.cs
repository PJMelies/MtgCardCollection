using MtgCardCollection.Core.Collections;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Tests.TestSupport;

/// <summary>Serves fixed rows and records every call. The real rules are covered by the integration tests.</summary>
internal sealed class FakeCollectionService : ICollectionService
{
    public List<CollectionRow> Rows { get; } = [];

    public List<CollectionQuery> Queries { get; } = [];

    public List<string> Changes { get; } = [];

    public EditResult EditResult { get; set; } = new(false, 1);

    public int QuantityAfterAdd { get; set; } = 1;

    /// <summary>When set, changes don't finish until this does.</summary>
    public Task Gate { get; set; } = Task.CompletedTask;

    public Exception? Failure { get; set; }

    public async Task<CollectionPage> GetPageAsync(int userId, CollectionQuery query, CancellationToken cancellationToken)
    {
        Queries.Add(query);
        await Task.Delay(5, cancellationToken); // like a real query, so render timing matches the app
        var rows = Rows.Skip(query.Skip).Take(query.Take).ToList();
        return new CollectionPage(rows, Rows.Count, Rows.Sum(r => r.Quantity), Rows.Count);
    }

    public async Task<int> AddAsync(
        int userId, Printing printing, EntryDetails details, int quantity, CancellationToken cancellationToken)
    {
        await RecordAsync($"add {printing.SetCode} {printing.CollectorNumber} {details.Finish} {details.Condition} {details.Language} x{quantity}, user {userId}");
        return QuantityAfterAdd;
    }

    public Task ChangeQuantityAsync(int userId, int entryId, int delta, CancellationToken cancellationToken) =>
        RecordAsync($"change {entryId} by {delta}, user {userId}");

    public async Task<EditResult> EditAsync(
        int userId, int entryId, EntryDetails details, int copies, CancellationToken cancellationToken)
    {
        await RecordAsync($"edit {entryId} {details.Finish} {details.Condition} {details.Language} x{copies}, user {userId}");
        return EditResult;
    }

    public Task RemoveAsync(int userId, int entryId, CancellationToken cancellationToken) =>
        RecordAsync($"remove {entryId}, user {userId}");

    private async Task RecordAsync(string change)
    {
        Changes.Add(change);
        await Gate;
        if (Failure is not null)
        {
            throw Failure;
        }
    }
}
