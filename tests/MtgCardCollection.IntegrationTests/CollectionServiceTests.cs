using Microsoft.EntityFrameworkCore;
using MtgCardCollection.Core.Collections;
using MtgCardCollection.Core.Entities;
using MtgCardCollection.Infrastructure.Collections;

namespace MtgCardCollection.IntegrationTests;

public class CollectionServiceTests(SqlServerFixture db) : DatabaseTest(db)
{
    private static readonly EntryDetails NearMint = new(Finish.Nonfoil, Condition.NM, "en");
    private static readonly EntryDetails LightlyPlayed = NearMint with { Condition = Condition.LP };

    private readonly CollectionService _service = new(db, TimeProvider.System);

    [Fact]
    public async Task Adding_the_same_combination_increases_quantity()
    {
        var user = await CreateUserAsync();
        var bolt = NewPrinting("Lightning Bolt");

        Assert.Equal(1, await _service.AddAsync(user, bolt, NearMint, 1, default));
        Assert.Equal(3, await _service.AddAsync(user, Copy(bolt), NearMint, 2, default));
        Assert.Equal(1, await _service.AddAsync(user, Copy(bolt), LightlyPlayed, 1, default));

        var page = await GetAsync(user);
        Assert.Equal((2, 4, 1), (page.EntryCount, page.CopyCount, page.PrintingCount));
    }

    [Fact]
    public async Task Concurrent_adds_are_all_counted()
    {
        var user = await CreateUserAsync();
        var bolt = NewPrinting("Lightning Bolt");

        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => _service.AddAsync(user, Copy(bolt), NearMint, 1, default)));

        Assert.Equal(10, Assert.Single((await GetAsync(user)).Rows).Quantity);
    }

    [Fact]
    public async Task Adding_refreshes_a_stored_printing_only_with_newer_data()
    {
        var user = await CreateUserAsync();
        var bolt = NewPrinting("Lightning Bolt");
        await _service.AddAsync(user, bolt, NearMint, 1, default);

        var newer = Copy(bolt);
        newer.Rarity = "mythic";
        newer.CollectorNumber = "77b";
        newer.SyncedUtc = bolt.SyncedUtc.AddDays(1);
        await _service.AddAsync(user, newer, NearMint, 1, default);
        await _service.AddAsync(user, Copy(bolt), NearMint, 1, default);

        await using var ctx = Db.CreateDbContext();
        var stored = await ctx.Printings.SingleAsync();
        Assert.Equal(("mythic", 77), (stored.Rarity, stored.CollectorNumberSort));
    }

    [Fact]
    public async Task Rejects_invalid_details()
    {
        var user = await CreateUserAsync();
        var nonfoilOnly = NewPrinting("Lightning Bolt", finishes: [Finish.Nonfoil]);

        await Assert.ThrowsAsync<CollectionException>(() =>
            _service.AddAsync(user, nonfoilOnly, NearMint with { Finish = Finish.Foil }, 1, default));
        await Assert.ThrowsAsync<CollectionException>(() =>
            _service.AddAsync(user, nonfoilOnly, NearMint with { Language = "tlh" }, 1, default));
        await Assert.ThrowsAsync<CollectionException>(() => _service.AddAsync(user, nonfoilOnly, NearMint, 0, default));

        await _service.AddAsync(user, nonfoilOnly, NearMint, 1, default);
        var id = await OnlyEntryIdAsync(user);
        await Assert.ThrowsAsync<CollectionException>(() =>
            _service.EditAsync(user, id, NearMint with { Finish = Finish.Foil }, 1, default));
        await Assert.ThrowsAsync<CollectionException>(() => _service.EditAsync(user, id, LightlyPlayed, 2, default));
    }

    [Fact]
    public async Task Quantity_changes_and_reaching_zero_deletes()
    {
        var user = await CreateUserAsync();
        await _service.AddAsync(user, NewPrinting("Lightning Bolt"), NearMint, 1, default);
        var id = await OnlyEntryIdAsync(user);

        await _service.ChangeQuantityAsync(user, id, 1, default);
        Assert.Equal(2, Assert.Single((await GetAsync(user)).Rows).Quantity);

        await _service.ChangeQuantityAsync(user, id, -1, default);
        await _service.ChangeQuantityAsync(user, id, -1, default);
        Assert.Empty((await GetAsync(user)).Rows);

        await Assert.ThrowsAsync<CollectionException>(() => _service.ChangeQuantityAsync(user, id, 1, default));
    }

    [Fact]
    public async Task Editing_all_copies_keeps_the_entry()
    {
        var user = await CreateUserAsync();
        await _service.AddAsync(user, NewPrinting("Lightning Bolt"), NearMint, 4, default);
        var before = Assert.Single((await GetAsync(user)).Rows);

        Assert.Equal(new EditResult(false, 4), await _service.EditAsync(user, before.EntryId, LightlyPlayed, 4, default));

        var after = Assert.Single((await GetAsync(user)).Rows);
        Assert.Equal(before with { Condition = Condition.LP, AvailableFinishes = after.AvailableFinishes }, after);
    }

    [Fact]
    public async Task Editing_some_copies_splits_the_entry()
    {
        var user = await CreateUserAsync();
        await _service.AddAsync(user, NewPrinting("Lightning Bolt"), NearMint, 4, default);

        var result = await _service.EditAsync(user, await OnlyEntryIdAsync(user), LightlyPlayed, 1, default);

        Assert.Equal(new EditResult(false, 1), result);
        Assert.Equal([(Condition.NM, 3), (Condition.LP, 1)], await QuantitiesAsync(user));
    }

    [Theory]
    [InlineData(4, new[] { 6 })]
    [InlineData(1, new[] { 3, 3 })]
    public async Task Editing_into_an_existing_combination_merges(int copies, int[] expected)
    {
        var user = await CreateUserAsync();
        var bolt = NewPrinting("Lightning Bolt");
        await _service.AddAsync(user, bolt, NearMint, 4, default);
        var id = await OnlyEntryIdAsync(user);
        await _service.AddAsync(user, Copy(bolt), LightlyPlayed, 2, default);
        var existing = (await GetAsync(user)).Rows.Single(r => r.Condition == Condition.LP);

        var result = await _service.EditAsync(user, id, LightlyPlayed, copies, default);

        Assert.Equal(new EditResult(true, 2 + copies), result);
        Assert.Equal(expected, (await QuantitiesAsync(user)).Select(q => q.Quantity));
        var target = (await GetAsync(user)).Rows.Single(r => r.Condition == Condition.LP);
        Assert.Equal((existing.EntryId, existing.AddedUtc), (target.EntryId, target.AddedUtc));
    }

    [Fact]
    public async Task Editing_without_changes_does_nothing()
    {
        var user = await CreateUserAsync();
        await _service.AddAsync(user, NewPrinting("Lightning Bolt"), NearMint, 4, default);

        var result = await _service.EditAsync(user, await OnlyEntryIdAsync(user), NearMint, 1, default);

        Assert.Equal(new EditResult(false, 4), result);
        Assert.Equal([(Condition.NM, 4)], await QuantitiesAsync(user));
    }

    [Fact]
    public async Task Other_users_entries_are_out_of_reach()
    {
        var owner = await CreateUserAsync();
        var other = await CreateUserAsync();
        await _service.AddAsync(owner, NewPrinting("Lightning Bolt"), NearMint, 2, default);
        var id = await OnlyEntryIdAsync(owner);

        Assert.Equal(0, (await GetAsync(other)).EntryCount);
        await Assert.ThrowsAsync<CollectionException>(() => _service.ChangeQuantityAsync(other, id, 1, default));
        await Assert.ThrowsAsync<CollectionException>(() => _service.EditAsync(other, id, LightlyPlayed, 1, default));
        await _service.RemoveAsync(other, id, default);
        Assert.Equal([(Condition.NM, 2)], await QuantitiesAsync(owner));

        await _service.RemoveAsync(owner, id, default);
        Assert.Empty((await GetAsync(owner)).Rows);
    }

    [Theory]
    [InlineData("bolt", 1)]
    [InlineData("alpha", 2)] // set name
    [InlineData("LEA", 2)] // exact set code
    [InlineData("le", 0)] // only part of a set code
    [InlineData("%", 0)]
    [InlineData("  ", 3)]
    public async Task Filter_matches_name_set_name_or_exact_set_code(string filter, int expected)
    {
        var user = await CreateUserAsync();
        await _service.AddAsync(user, NewPrinting("Lightning Bolt", "lea", "Alpha Edition"), NearMint, 2, default);
        await _service.AddAsync(user, NewPrinting("Shivan Dragon", "lea", "Alpha Edition"), NearMint, 2, default);
        await _service.AddAsync(user, NewPrinting("Opt", "xln", "Ixalan"), NearMint, 2, default);

        var page = await GetAsync(user, filter: filter);

        Assert.Equal((expected, expected * 2, expected), (page.Rows.Count, page.CopyCount, page.PrintingCount));
    }

    [Fact]
    public async Task Set_sort_uses_binder_order()
    {
        var user = await CreateUserAsync();
        foreach (var (set, number) in new[] { ("B", "1"), ("A", "10a"), ("A", "2"), ("A", "10"), ("A", "1") })
        {
            await _service.AddAsync(user, NewPrinting("X", set, set, number), NearMint, 1, default);
        }

        var ascending = (await GetAsync(user, CollectionSort.Set)).Rows.Select(r => r.SetName + r.CollectorNumber);
        var descending = (await GetAsync(user, CollectionSort.Set, true)).Rows.Select(r => r.SetName + r.CollectorNumber);

        Assert.Equal(["A1", "A2", "A10", "A10a", "B1"], ascending);
        Assert.Equal(["B1", "A1", "A2", "A10", "A10a"], descending);
    }

    [Fact]
    public async Task Sorts_by_condition_quantity_name_and_date_added()
    {
        var user = await CreateUserAsync();
        var quantity = 1;
        foreach (var condition in new[] { Condition.MP, Condition.DMG, Condition.NM, Condition.HP, Condition.LP })
        {
            await _service.AddAsync(user, NewPrinting("Card " + condition), NearMint with { Condition = condition }, quantity++, default);
        }

        async Task AssertOrder(CollectionSort sort, bool descending, params Condition[] expected) =>
            Assert.Equal(expected, (await GetAsync(user, sort, descending)).Rows.Select(r => r.Condition));

        await AssertOrder(CollectionSort.Condition, false, Condition.NM, Condition.LP, Condition.MP, Condition.HP, Condition.DMG);
        await AssertOrder(CollectionSort.Condition, true, Condition.DMG, Condition.HP, Condition.MP, Condition.LP, Condition.NM);
        await AssertOrder(CollectionSort.Quantity, false, Condition.MP, Condition.DMG, Condition.NM, Condition.HP, Condition.LP);
        await AssertOrder(CollectionSort.Name, false, Condition.DMG, Condition.HP, Condition.LP, Condition.MP, Condition.NM);
        await AssertOrder(CollectionSort.Added, true, Condition.LP, Condition.HP, Condition.NM, Condition.DMG, Condition.MP);
    }

    [Fact]
    public async Task Totals_cover_all_pages()
    {
        var user = await CreateUserAsync();
        for (var i = 1; i <= 3; i++)
        {
            await _service.AddAsync(user, NewPrinting("X", number: i.ToString()), NearMint, i, default);
        }

        var page = await _service.GetPageAsync(user, new CollectionQuery(null, CollectionSort.Set, false, 2, 2), default);

        Assert.Equal("3", Assert.Single(page.Rows).CollectorNumber);
        Assert.Equal((3, 6, 3), (page.EntryCount, page.CopyCount, page.PrintingCount));
    }

    private Task<CollectionPage> GetAsync(
        int user, CollectionSort sort = CollectionSort.Added, bool descending = false, string? filter = null) =>
        _service.GetPageAsync(user, new CollectionQuery(filter, sort, descending, 0, 100), default);

    private async Task<int> OnlyEntryIdAsync(int user) => Assert.Single((await GetAsync(user)).Rows).EntryId;

    private async Task<List<(Condition Condition, int Quantity)>> QuantitiesAsync(int user) =>
        [.. (await GetAsync(user, CollectionSort.Condition)).Rows.Select(r => (r.Condition, r.Quantity))];

    private async Task<int> CreateUserAsync()
    {
        await using var ctx = Db.CreateDbContext();
        var user = new AppUser { Email = "me@example.com", DisplayName = "Me", CreatedUtc = DateTime.UtcNow, LastLoginUtc = DateTime.UtcNow };
        ctx.Users.Add(user);
        await ctx.SaveChangesAsync();
        return user.Id;
    }

    private static Printing NewPrinting(
        string name, string setCode = "lea", string setName = "Alpha", string number = "1", List<Finish>? finishes = null) => new()
        {
            ScryfallId = Guid.NewGuid(),
            Name = name,
            SetCode = setCode,
            SetName = setName,
            CollectorNumber = number,
            Lang = "en",
            Rarity = "common",
            Finishes = finishes ?? [Finish.Nonfoil, Finish.Foil],
            ScryfallUri = "https://scryfall.com/",
            RawJson = "{}",
            SyncedUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
        };

    private static Printing Copy(Printing p)
    {
        var copy = NewPrinting(p.Name, p.SetCode, p.SetName, p.CollectorNumber, [.. p.Finishes]);
        copy.ScryfallId = p.ScryfallId;
        copy.SyncedUtc = p.SyncedUtc;
        return copy;
    }
}
