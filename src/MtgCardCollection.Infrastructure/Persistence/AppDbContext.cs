using Microsoft.EntityFrameworkCore;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();

    public DbSet<UserLogin> UserLogins => Set<UserLogin>();

    public DbSet<Printing> Printings => Set<Printing>();

    public DbSet<CollectionEntry> CollectionEntries => Set<CollectionEntry>();

    public DbSet<Card> Cards => Set<Card>();

    public DbSet<Deck> Decks => Set<Deck>();

    public DbSet<DeckCard> DeckCards => Set<DeckCard>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // All timestamps are UTC datetime2; mark them Utc on the way out so callers never see Kind=Unspecified.
        configurationBuilder.Properties<DateTime>()
            .HaveColumnType("datetime2")
            .HaveConversion<UtcDateTimeConverter>();
    }
}
