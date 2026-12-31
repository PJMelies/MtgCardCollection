using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Infrastructure.Persistence.Configurations;

internal sealed class DeckCardConfiguration : IEntityTypeConfiguration<DeckCard>
{
    public void Configure(EntityTypeBuilder<DeckCard> builder)
    {
        builder.ToTable("DeckCards", t => t.HasCheckConstraint("CK_DeckCards_Quantity_Positive", "[Quantity] > 0"));
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Section).HasConversion<string>().HasMaxLength(10);

        builder.HasOne<Deck>()
            .WithMany(d => d.Cards)
            .HasForeignKey(c => c.DeckId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.Card)
            .WithMany()
            .HasForeignKey(c => c.OracleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.PreferredPrinting)
            .WithMany()
            .HasForeignKey(c => c.PreferredScryfallId)
            .OnDelete(DeleteBehavior.Restrict);

        // No filter, so that two rows without a preferred printing still collide.
        builder.HasIndex(c => new { c.DeckId, c.OracleId, c.Section, c.PreferredScryfallId })
            .IsUnique()
            .HasFilter(null);
    }
}
