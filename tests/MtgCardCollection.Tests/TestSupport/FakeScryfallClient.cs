using MtgCardCollection.Core.Entities;
using MtgCardCollection.Core.Scryfall;

namespace MtgCardCollection.Tests.TestSupport;

internal sealed class FakeScryfallClient : IScryfallClient
{
    public List<string> Names { get; } = [];

    public List<Printing> Printings { get; } = [];

    public List<string> Calls { get; } = [];

    public Exception? Failure { get; set; }

    /// <summary>When it returns a task, that query doesn't answer until the task finishes.</summary>
    public Func<string, Task?> Gate { get; set; } = _ => null;

    public async Task<IReadOnlyList<string>> AutocompleteAsync(string query, CancellationToken cancellationToken)
    {
        await RecordAsync("names " + query, query);
        return [.. Names];
    }

    public async Task<IReadOnlyList<Printing>> SearchPrintingsAsync(string exactName, CancellationToken cancellationToken)
    {
        await RecordAsync("printings " + exactName, exactName);
        return [.. Printings];
    }

    public Task<Printing?> GetPrintingAsync(Guid scryfallId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<IReadOnlyDictionary<string, Card>> GetCardsByNameAsync(
        IReadOnlyCollection<string> names, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    private async Task RecordAsync(string call, string query)
    {
        Calls.Add(call);
        await (Gate(query) ?? Task.Delay(5));
        if (Failure is not null)
        {
            throw Failure;
        }
    }
}
