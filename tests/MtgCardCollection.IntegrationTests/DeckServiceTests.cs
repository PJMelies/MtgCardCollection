using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MtgCardCollection.Core.Decks;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Core.Scryfall;
using MtgCardCollection.Infrastructure.Decks;

namespace MtgCardCollection.IntegrationTests;

public class DeckServiceTests : DatabaseTest
{
    private readonly StubScryfallClient _scryfall = new();
    private readonly Clock _clock = new();
    private readonly DeckService _service;

    public DeckServiceTests(SqlServerFixture db) : base(db)
    {
        var services = new ServiceCollection().AddSingleton<IScryfallClient>(_scryfall).BuildServiceProvider();
        _service = new DeckService(db, services.GetRequiredService<IServiceScopeFactory>(), _clock);
        _scryfall.Add("Mountain", typeLine: "Basic Land — Mountain");
        _scryfall.Add("Lightning Bolt");
        _scryfall.Add("Fire // Ice");
    }

    private const string Burn = "56 Mountain\n2 Lightning Bolt\n2 Fire/Ice\n\n2 Lightning Bolt";

    [Fact]
    public async Task Saves_a_legal_deck()
    {
        var user = await CreateUserAsync();

        var result = await _service.UploadAsync(user, " Burn ", DeckFormat.Legacy, Burn, default);

        Assert.Empty(result.Problems);
        var deck = await _service.GetAsync(user, result.DeckId!.Value, default);
        Assert.NotNull(deck);
        Assert.Equal(("Burn", 60, 2, true), (deck.Summary.Name, deck.Summary.MainCount, deck.Summary.SideboardCount, deck.Summary.IsLegal));
        Assert.Equal(4, deck.Cards.Count);
    }

    [Fact]
    public async Task Rejects_with_every_problem_and_saves_nothing()
    {
        var user = await CreateUserAsync();

        var result = await _service.UploadAsync(
            user, "", DeckFormat.Legacy, "55 Mountain\n5 Lightning Bolt\n1 Blorp\nnonsense", default);

        Assert.Null(result.DeckId);
        Assert.Equal(
            [
                "Give the deck a name.",
                "Line 4: can't read \"nonsense\".",
                "Line 3: there's no card named \"Blorp\".",
                "Lightning Bolt: 4 allowed, found 5.",
            ],
            result.Problems);
        Assert.Empty(await _service.ListAsync(user, default));
    }

    [Fact]
    public async Task Names_are_unique_per_user()
    {
        var mine = await CreateUserAsync();
        var theirs = await CreateUserAsync();
        await _service.UploadAsync(mine, "Burn", DeckFormat.Legacy, Burn, default);

        var again = await _service.UploadAsync(mine, "burn", DeckFormat.Vintage, Burn, default);
        var other = await _service.UploadAsync(theirs, "Burn", DeckFormat.Legacy, Burn, default);

        Assert.Equal(["You already have a deck named \"burn\"."], again.Problems);
        Assert.NotNull(other.DeckId);

        var second = await _service.UploadAsync(mine, "Second", DeckFormat.Legacy, Burn, default);
        await Assert.ThrowsAsync<DeckException>(() => _service.RenameAsync(mine, second.DeckId!.Value, "Burn", default));
        await _service.RenameAsync(mine, second.DeckId!.Value, "Third", default);
        Assert.Equal(["Burn", "Third"], (await _service.ListAsync(mine, default)).Select(d => d.Name));
    }

    [Fact]
    public async Task Another_users_deck_is_out_of_reach()
    {
        var mine = await CreateUserAsync();
        var theirs = await CreateUserAsync();
        var id = (await _service.UploadAsync(mine, "Burn", DeckFormat.Legacy, Burn, default)).DeckId!.Value;

        Assert.Null(await _service.GetAsync(theirs, id, default));
        await Assert.ThrowsAsync<DeckException>(() => _service.RenameAsync(theirs, id, "Mine now", default));
        await Assert.ThrowsAsync<DeckException>(() => _service.CheckLegalityAsync(theirs, id, default));
        await _service.DeleteAsync(theirs, id, default);
        Assert.Single(await _service.ListAsync(mine, default));

        await _service.DeleteAsync(mine, id, default);
        Assert.Empty(await _service.ListAsync(mine, default));
    }

    [Fact]
    public async Task Card_data_is_reused_for_a_day_and_a_check_picks_up_a_ban()
    {
        var user = await CreateUserAsync();
        var id = (await _service.UploadAsync(user, "Burn", DeckFormat.Legacy, Burn, default)).DeckId!.Value;
        _scryfall.Add("Lightning Bolt", legacy: Legality.Banned);

        await _service.CheckLegalityAsync(user, id, default);
        Assert.Equal(1, _scryfall.Calls);
        Assert.True((await _service.GetAsync(user, id, default))!.Summary.IsLegal);

        _clock.Offset = TimeSpan.FromHours(25);
        await _service.CheckLegalityAsync(user, id, default);
        var deck = (await _service.GetAsync(user, id, default))!;
        Assert.Equal(2, _scryfall.Calls);
        Assert.False(deck.Summary.IsLegal);
        Assert.Equal(["Lightning Bolt is banned in Legacy."], deck.Problems);
    }

    private async Task<int> CreateUserAsync()
    {
        await using var db = Db.CreateDbContext();
        var user = new AppUser { Email = "a@example.test", DisplayName = "A" };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user.Id;
    }

    private sealed class Clock : TimeProvider
    {
        public TimeSpan Offset { get; set; }

        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Offset;
    }

    private sealed class StubScryfallClient : IScryfallClient
    {
        private readonly Dictionary<string, Card> _cards = new(StringComparer.OrdinalIgnoreCase);

        public int Calls { get; private set; }

        public void Add(string name, string typeLine = "Instant", Legality legacy = Legality.Legal)
        {
            var front = CardNames.FrontFace(name);
            _cards[front] = new Card
            {
                OracleId = _cards.TryGetValue(front, out var existing) ? existing.OracleId : Guid.NewGuid(),
                Name = name,
                FrontName = front,
                TypeLine = typeLine,
                VintageLegality = Legality.Legal,
                LegacyLegality = legacy,
                PremodernLegality = Legality.Legal,
            };
        }

        public Task<IReadOnlyDictionary<string, Card>> GetCardsByNameAsync(
            IReadOnlyCollection<string> names, CancellationToken cancellationToken)
        {
            Calls++;
            var found = names
                .Where(_cards.ContainsKey)
                .ToDictionary(n => n, n => Fresh(_cards[n]), StringComparer.OrdinalIgnoreCase);
            return Task.FromResult<IReadOnlyDictionary<string, Card>>(found);
        }

        private static Card Fresh(Card c) => new()
        {
            OracleId = c.OracleId,
            Name = c.Name,
            FrontName = c.FrontName,
            TypeLine = c.TypeLine,
            VintageLegality = c.VintageLegality,
            LegacyLegality = c.LegacyLegality,
            PremodernLegality = c.PremodernLegality,
            SyncedUtc = DateTime.UtcNow,
        };

        public Task<IReadOnlyList<string>> AutocompleteAsync(string query, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Printing>> SearchPrintingsAsync(string exactName, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Printing?> GetPrintingAsync(Guid scryfallId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
