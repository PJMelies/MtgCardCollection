using Microsoft.EntityFrameworkCore;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.IntegrationTests;

public class SchemaConstraintTests(SqlServerFixture db) : DatabaseTest(db)
{
    private static readonly DateTime Now = DateTime.UtcNow;

    private async Task<(int UserId, Guid CardId)> SeedAsync()
    {
        await using var ctx = Db.CreateDbContext();
        var user = new AppUser { Email = "me@example.com", DisplayName = "Me", CreatedUtc = Now, LastLoginUtc = Now };
        var card = new Card
        {
            ScryfallId = Guid.NewGuid(),
            Name = "Lightning Bolt",
            SetCode = "sld",
            SetName = "Secret Lair Drop",
            CollectorNumber = "1638★",
            Lang = "en",
            Rarity = "rare",
            Finishes = [Finish.Nonfoil, Finish.Foil],
            ScryfallUri = "https://scryfall.com/card/sld/1638★/lightning-bolt",
            RawJson = "{}",
            SyncedUtc = Now,
        };
        ctx.AddRange(user, card);
        await ctx.SaveChangesAsync();
        return (user.Id, card.ScryfallId);
    }

    private static CollectionEntry Entry(int userId, Guid cardId, int quantity = 1) => new()
    {
        UserId = userId,
        ScryfallId = cardId,
        Finish = Finish.Foil,
        Condition = Condition.NM,
        Language = "en",
        Quantity = quantity,
        CreatedUtc = Now,
        UpdatedUtc = Now,
    };

    [Fact]
    public async Task Card_round_trips_finishes_and_odd_collector_number()
    {
        var (_, cardId) = await SeedAsync();

        await using var ctx = Db.CreateDbContext();
        var card = await ctx.Cards.SingleAsync(c => c.ScryfallId == cardId);
        Assert.Equal("1638★", card.CollectorNumber);
        Assert.Equal([Finish.Nonfoil, Finish.Foil], card.Finishes);
    }

    [Fact]
    public async Task Enums_are_stored_as_strings()
    {
        var (userId, cardId) = await SeedAsync();
        await using (var ctx = Db.CreateDbContext())
        {
            ctx.CollectionEntries.Add(Entry(userId, cardId));
            await ctx.SaveChangesAsync();
        }

        await using var read = Db.CreateDbContext();
        var finish = await read.Database
            .SqlQuery<string>($"SELECT TOP 1 Finish AS Value FROM CollectionEntries")
            .SingleAsync();
        Assert.Equal("Foil", finish);
    }

    [Fact]
    public async Task Quantity_must_be_positive()
    {
        var (userId, cardId) = await SeedAsync();
        await using var ctx = Db.CreateDbContext();
        ctx.CollectionEntries.Add(Entry(userId, cardId, quantity: 0));

        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }

    [Fact]
    public async Task Entry_combination_is_unique_per_user()
    {
        var (userId, cardId) = await SeedAsync();
        await using var ctx = Db.CreateDbContext();
        ctx.CollectionEntries.AddRange(Entry(userId, cardId), Entry(userId, cardId));

        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }
}
