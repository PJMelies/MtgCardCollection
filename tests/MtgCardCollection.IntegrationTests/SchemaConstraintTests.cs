using Microsoft.EntityFrameworkCore;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.IntegrationTests;

public class SchemaConstraintTests(SqlServerFixture db) : DatabaseTest(db)
{
    private static readonly DateTime Now = DateTime.UtcNow;

    private async Task<(int UserId, Guid PrintingId)> SeedAsync(string collectorNumber = "1638★")
    {
        await using var ctx = Db.CreateDbContext();
        var user = new AppUser { Email = "me@example.com", DisplayName = "Me", CreatedUtc = Now, LastLoginUtc = Now };
        var printing = new Printing
        {
            ScryfallId = Guid.NewGuid(),
            Name = "Lightning Bolt",
            SetCode = "sld",
            SetName = "Secret Lair Drop",
            CollectorNumber = collectorNumber,
            Lang = "en",
            Rarity = "rare",
            Finishes = [Finish.Nonfoil, Finish.Foil],
            ScryfallUri = "https://scryfall.com/card/sld/1638★/lightning-bolt",
            RawJson = "{}",
            SyncedUtc = Now,
        };
        ctx.AddRange(user, printing);
        await ctx.SaveChangesAsync();
        return (user.Id, printing.ScryfallId);
    }

    private static CollectionEntry Entry(int userId, Guid printingId, int quantity = 1) => new()
    {
        UserId = userId,
        ScryfallId = printingId,
        Finish = Finish.Foil,
        Condition = Condition.NM,
        Language = "en",
        Quantity = quantity,
        CreatedUtc = Now,
        UpdatedUtc = Now,
    };

    [Fact]
    public async Task Printing_round_trips_finishes_and_odd_collector_number()
    {
        var (_, printingId) = await SeedAsync();

        await using var ctx = Db.CreateDbContext();
        var printing = await ctx.Printings.SingleAsync(p => p.ScryfallId == printingId);
        Assert.Equal("1638★", printing.CollectorNumber);
        Assert.Equal([Finish.Nonfoil, Finish.Foil], printing.Finishes);
    }

    [Theory]
    [InlineData("7", 7)]
    [InlineData("10a", 10)]
    [InlineData("1638★", 1638)]
    [InlineData("MH2-186", 186)]
    [InlineData("A²", null)]
    [InlineData("★", null)]
    [InlineData("99999999999", null)] // overflows int
    public async Task Collector_number_sort_is_the_last_run_of_digits(string collectorNumber, int? expected)
    {
        var (_, printingId) = await SeedAsync(collectorNumber);

        await using var ctx = Db.CreateDbContext();
        var printing = await ctx.Printings.SingleAsync(p => p.ScryfallId == printingId);
        Assert.Equal(expected, printing.CollectorNumberSort);
    }

    [Fact]
    public async Task Enums_are_stored_as_strings()
    {
        var (userId, printingId) = await SeedAsync();
        await using (var ctx = Db.CreateDbContext())
        {
            ctx.CollectionEntries.Add(Entry(userId, printingId));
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
        var (userId, printingId) = await SeedAsync();
        await using var ctx = Db.CreateDbContext();
        ctx.CollectionEntries.Add(Entry(userId, printingId, quantity: 0));

        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }

    [Fact]
    public async Task Entry_combination_is_unique_per_user()
    {
        var (userId, printingId) = await SeedAsync();
        await using var ctx = Db.CreateDbContext();
        ctx.CollectionEntries.AddRange(Entry(userId, printingId), Entry(userId, printingId));

        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }
}
