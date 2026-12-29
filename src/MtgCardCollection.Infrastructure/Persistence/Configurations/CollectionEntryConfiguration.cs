using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Infrastructure.Persistence.Configurations;

internal sealed class CollectionEntryConfiguration : IEntityTypeConfiguration<CollectionEntry>
{
    public void Configure(EntityTypeBuilder<CollectionEntry> builder)
    {
        builder.ToTable("CollectionEntries", t =>
            t.HasCheckConstraint("CK_CollectionEntries_Quantity_Positive", "[Quantity] > 0"));
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Finish).HasConversion<string>().HasMaxLength(10);
        builder.Property(e => e.Condition).HasConversion<string>().HasMaxLength(10);
        builder.Property(e => e.Language).HasMaxLength(10).IsRequired().HasDefaultValue("en");

        builder.HasOne(e => e.User)
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Printing)
            .WithMany()
            .HasForeignKey(e => e.ScryfallId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.UserId, e.ScryfallId, e.Finish, e.Condition, e.Language }).IsUnique();
    }
}
