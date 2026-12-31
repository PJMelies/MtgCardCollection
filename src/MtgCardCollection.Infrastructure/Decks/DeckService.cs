using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MtgCardCollection.Core.Decks;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Core.Scryfall;
using MtgCardCollection.Infrastructure.Persistence;

namespace MtgCardCollection.Infrastructure.Decks;

// The Scryfall client is a typed HttpClient, so take a fresh one per call instead of holding it in this singleton.
internal sealed class DeckService(
    IDbContextFactory<AppDbContext> dbFactory, IServiceScopeFactory scopes, TimeProvider time) : IDeckService
{
    private const int DuplicateKeyError = 2627;
    private const int DuplicateIndexError = 2601;

    private static readonly TimeSpan CardLifetime = TimeSpan.FromHours(24);

    public async Task<IReadOnlyList<DeckSummary>> ListAsync(int userId, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        return await Summaries(db.Decks.Where(d => d.UserId == userId).OrderBy(d => d.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<DeckDetail?> GetAsync(int userId, int deckId, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var decks = db.Decks.Where(d => d.UserId == userId && d.Id == deckId);
        var summary = await Summaries(decks).SingleOrDefaultAsync(cancellationToken);
        if (summary is null)
        {
            return null;
        }

        var problems = await decks.Select(d => d.LegalityProblems).SingleOrDefaultAsync(cancellationToken);
        var cards = await decks
            .SelectMany(d => d.Cards)
            .OrderBy(c => c.Card.Name)
            .Select(c => new DeckCardRow(c.Card.Name, c.Card.ManaCost, c.Card.TypeLine, c.Section, c.Quantity))
            .ToListAsync(cancellationToken);
        return new DeckDetail(summary, problems?.Split('\n') ?? [], cards);
    }

    public async Task<UploadResult> UploadAsync(
        int userId, string name, DeckFormat format, string deckList, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(format))
        {
            return new UploadResult(null, ["Choose a format."]);
        }

        var problems = new List<string>();
        name = name.Trim();
        if (await NameProblemAsync(userId, name, exceptDeckId: null, cancellationToken) is { } nameProblem)
        {
            problems.Add(nameProblem);
        }

        var list = DeckListParser.Parse(deckList);
        problems.AddRange(list.Problems);

        var cards = await GetCardsAsync([.. list.Lines.Select(l => l.Name)], cancellationToken);
        problems.AddRange(list.Lines
            .Where(l => !cards.ContainsKey(l.Name))
            .Select(l => $"Line {l.LineNumber}: there's no card named \"{l.Name}\"."));

        var known = list.Lines.Where(l => cards.ContainsKey(l.Name)).ToList();
        problems.AddRange(DeckRules.Validate(
            format,
            list.CountOf(DeckSection.Main),
            list.CountOf(DeckSection.Sideboard),
            known.Select(l => (cards[l.Name], l.Quantity))));
        if (problems.Count > 0)
        {
            return new UploadResult(null, problems);
        }

        var now = time.GetUtcNow().UtcDateTime;
        var deck = new Deck
        {
            UserId = userId,
            Name = name,
            Format = format,
            CreatedUtc = now,
            UpdatedUtc = now,
            LegalityCheckedUtc = now,
            Cards =
            [
                .. known
                    .GroupBy(l => (cards[l.Name].OracleId, l.Section))
                    .Select(g => new DeckCard
                    {
                        OracleId = g.Key.OracleId,
                        Section = g.Key.Section,
                        Quantity = g.Sum(l => l.Quantity),
                    }),
            ],
        };

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        db.Decks.Add(deck);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsDuplicate(ex))
        {
            return new UploadResult(null, [NameTaken(name)]);
        }

        return new UploadResult(deck.Id, []);
    }

    public async Task RenameAsync(int userId, int deckId, string name, CancellationToken cancellationToken)
    {
        name = name.Trim();
        if (await NameProblemAsync(userId, name, deckId, cancellationToken) is { } problem)
        {
            throw new DeckException(problem);
        }

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var deck = await FindAsync(db.Decks, userId, deckId, cancellationToken);
        deck.Name = name;
        deck.UpdatedUtc = time.GetUtcNow().UtcDateTime;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsDuplicate(ex))
        {
            throw new DeckException(NameTaken(name));
        }
    }

    public async Task DeleteAsync(int userId, int deckId, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        await db.Decks.Where(d => d.UserId == userId && d.Id == deckId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task CheckLegalityAsync(int userId, int deckId, CancellationToken cancellationToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var deck = await FindAsync(db.Decks.Include(d => d.Cards).ThenInclude(c => c.Card), userId, deckId, cancellationToken);

        var refreshed = (await GetCardsAsync([.. deck.Cards.Select(c => c.Card.FrontName)], cancellationToken))
            .Values
            .DistinctBy(c => c.OracleId)
            .ToDictionary(c => c.OracleId);

        var problems = DeckRules.Validate(
            deck.Format,
            deck.Cards.Where(c => c.Section == DeckSection.Main).Sum(c => c.Quantity),
            deck.Cards.Where(c => c.Section == DeckSection.Sideboard).Sum(c => c.Quantity),
            deck.Cards.Select(c => (refreshed.GetValueOrDefault(c.OracleId) ?? c.Card, c.Quantity)));

        deck.LegalityCheckedUtc = time.GetUtcNow().UtcDateTime;
        deck.LegalityProblems = problems.Count == 0 ? null : string.Join('\n', problems);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Cards keyed by the names asked for, from the database when fetched in the last 24 hours and otherwise from
    /// Scryfall, which also updates the database. Unknown names are absent.
    /// </summary>
    private async Task<Dictionary<string, Card>> GetCardsAsync(List<string> names, CancellationToken cancellationToken)
    {
        var freshAfter = time.GetUtcNow().UtcDateTime - CardLifetime;
        var fronts = names.Select(CardNames.FrontFace).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var stored = await db.Cards.AsNoTracking()
            .Where(c => fronts.Contains(c.FrontName) && c.SyncedUtc > freshAfter)
            .ToListAsync(cancellationToken);
        var byFront = stored
            .DistinctBy(c => c.FrontName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(c => c.FrontName, StringComparer.OrdinalIgnoreCase);

        var wanted = fronts.Where(f => !byFront.ContainsKey(f)).ToList();
        if (wanted.Count > 0)
        {
            using var scope = scopes.CreateScope();
            var fetched = await scope.ServiceProvider.GetRequiredService<IScryfallClient>()
                .GetCardsByNameAsync(wanted, cancellationToken);
            await StoreAsync([.. fetched.Values.DistinctBy(c => c.OracleId)], cancellationToken);
            foreach (var (front, card) in fetched)
            {
                byFront[front] = card;
            }
        }

        var result = new Dictionary<string, Card>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in names)
        {
            if (byFront.TryGetValue(CardNames.FrontFace(name), out var card))
            {
                result[name] = card;
            }
        }

        return result;
    }

    private async Task StoreAsync(List<Card> cards, CancellationToken cancellationToken)
    {
        // A second attempt covers someone else inserting one of these cards in between.
        for (var attempt = 1; ; attempt++)
        {
            await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
            var ids = cards.Select(c => c.OracleId).ToList();
            var stored = await db.Cards.Where(c => ids.Contains(c.OracleId))
                .ToDictionaryAsync(c => c.OracleId, cancellationToken);
            foreach (var card in cards)
            {
                if (stored.TryGetValue(card.OracleId, out var existing))
                {
                    db.Entry(existing).CurrentValues.SetValues(card);
                }
                else
                {
                    db.Cards.Add(card);
                }
            }

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return;
            }
            catch (DbUpdateException ex) when (attempt == 1 && IsDuplicate(ex))
            {
            }
        }
    }

    private async Task<string?> NameProblemAsync(
        int userId, string name, int? exceptDeckId, CancellationToken cancellationToken)
    {
        if (name.Length == 0)
        {
            return "Give the deck a name.";
        }

        if (name.Length > IDeckService.MaxNameLength)
        {
            return $"A deck name can be at most {IDeckService.MaxNameLength} characters.";
        }

        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var taken = await db.Decks.AnyAsync(
            d => d.UserId == userId && d.Name == name && d.Id != exceptDeckId, cancellationToken);
        return taken ? NameTaken(name) : null;
    }

    private static string NameTaken(string name) => $"You already have a deck named \"{name}\".";

    private static bool IsDuplicate(DbUpdateException ex) =>
        ex.InnerException is SqlException { Number: DuplicateKeyError or DuplicateIndexError };

    private static async Task<Deck> FindAsync(
        IQueryable<Deck> decks, int userId, int deckId, CancellationToken cancellationToken) =>
        await decks.SingleOrDefaultAsync(d => d.UserId == userId && d.Id == deckId, cancellationToken)
        ?? throw new DeckException("That deck no longer exists.");

    private static IQueryable<DeckSummary> Summaries(IQueryable<Deck> decks) =>
        decks.Select(d => new DeckSummary(
            d.Id,
            d.Name,
            d.Format,
            d.Cards.Where(c => c.Section == DeckSection.Main).Sum(c => c.Quantity),
            d.Cards.Where(c => c.Section == DeckSection.Sideboard).Sum(c => c.Quantity),
            d.LegalityProblems == null,
            d.LegalityCheckedUtc));
}
