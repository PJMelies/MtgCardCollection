using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Infrastructure.Persistence.Configurations;

internal sealed class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> builder)
    {
        builder.ToTable("Cards");
        builder.HasKey(c => c.ScryfallId);
        builder.Property(c => c.ScryfallId).ValueGeneratedNever();

        builder.Property(c => c.Name).HasMaxLength(300).IsRequired();
        builder.Property(c => c.SetCode).HasMaxLength(20).IsRequired();
        builder.Property(c => c.SetName).HasMaxLength(200).IsRequired();
        builder.Property(c => c.CollectorNumber).HasMaxLength(20).IsRequired();
        builder.Property(c => c.Lang).HasMaxLength(10).IsRequired();
        builder.Property(c => c.Rarity).HasMaxLength(20).IsRequired();
        builder.Property(c => c.TypeLine).HasMaxLength(300);
        builder.Property(c => c.ManaCost).HasMaxLength(100);
        builder.Property(c => c.ImageSmallUri).HasMaxLength(500);
        builder.Property(c => c.ImageNormalUri).HasMaxLength(500);
        builder.Property(c => c.ScryfallUri).HasMaxLength(500).IsRequired();
        builder.Property(c => c.RawJson).IsRequired();

        builder.Property(c => c.Finishes)
            .HasMaxLength(50)
            .IsRequired()
            .HasConversion(
                v => FinishList.ToColumn(v),
                v => FinishList.FromColumn(v),
                new ValueComparer<List<Finish>>(
                    (a, b) => a!.SequenceEqual(b!),
                    v => v.Aggregate(0, (hash, f) => HashCode.Combine(hash, f)),
                    v => v.ToList()));

        builder.HasIndex(c => c.OracleId);
        builder.HasIndex(c => new { c.SetCode, c.CollectorNumber });
    }
}

/// <summary>Stores finishes as a comma-separated list of enum names, e.g. "Nonfoil,Foil".</summary>
internal static class FinishList
{
    public static string ToColumn(List<Finish> finishes) => string.Join(',', finishes);

    public static List<Finish> FromColumn(string value) =>
        [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Enum.Parse<Finish>)];
}
