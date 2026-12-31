using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MtgCardCollection.Core.Decks;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Infrastructure.Persistence.Configurations;

internal sealed class DeckConfiguration : IEntityTypeConfiguration<Deck>
{
    public void Configure(EntityTypeBuilder<Deck> builder)
    {
        builder.ToTable("Decks");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Name).HasMaxLength(IDeckService.MaxNameLength).IsRequired();
        builder.Property(d => d.Format).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(d => d.User)
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(d => new { d.UserId, d.Name }).IsUnique();
    }
}
