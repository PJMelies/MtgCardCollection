using MtgCardCollection.Core.Decks;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Tests.TestSupport;

internal sealed class FakeDeckService : IDeckService
{
    public List<DeckSummary> Decks { get; } = [];

    public DeckDetail? Detail { get; set; }

    public UploadResult UploadResult { get; set; } = new(1, []);

    public List<string> Changes { get; } = [];

    public Task<IReadOnlyList<DeckSummary>> ListAsync(int userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DeckSummary>>([.. Decks]);

    public Task<DeckDetail?> GetAsync(int userId, int deckId, CancellationToken cancellationToken) =>
        Task.FromResult(Detail);

    public Task<UploadResult> UploadAsync(
        int userId, string name, DeckFormat format, string deckList, CancellationToken cancellationToken)
    {
        Changes.Add($"upload {name} {format} {deckList}, user {userId}");
        return Task.FromResult(UploadResult);
    }

    public Task RenameAsync(int userId, int deckId, string name, CancellationToken cancellationToken) =>
        Record($"rename {deckId} {name}, user {userId}");

    public Task DeleteAsync(int userId, int deckId, CancellationToken cancellationToken) =>
        Record($"delete {deckId}, user {userId}");

    public Task CheckLegalityAsync(int userId, int deckId, CancellationToken cancellationToken) =>
        Record($"check {deckId}, user {userId}");

    private Task Record(string change)
    {
        Changes.Add(change);
        return Task.CompletedTask;
    }
}
