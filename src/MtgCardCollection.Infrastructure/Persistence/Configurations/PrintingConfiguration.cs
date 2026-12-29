using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Infrastructure.Persistence.Configurations;

internal sealed class PrintingConfiguration : IEntityTypeConfiguration<Printing>
{
    // Reversed so the first digit run found is the last one in the original. The binary collation keeps [0-9] to ASCII
    // digits; the appended 'x' guarantees a terminator; NULLIF stops '' from casting to 0.
    private const string ReversedNumber = "REVERSE([CollectorNumber]) COLLATE Latin1_General_BIN2";
    private const string FromLastDigit =
        $"SUBSTRING({ReversedNumber}, PATINDEX('%[0-9]%', {ReversedNumber}), 20) + 'x'";
    private const string CollectorNumberSortSql =
        $"TRY_CAST(NULLIF(REVERSE(LEFT({FromLastDigit}, PATINDEX('%[^0-9]%', {FromLastDigit}) - 1)), '') AS int)";

    public void Configure(EntityTypeBuilder<Printing> builder)
    {
        builder.ToTable("Printings");
        builder.HasKey(p => p.ScryfallId);
        builder.Property(p => p.ScryfallId).ValueGeneratedNever();

        builder.Property(p => p.Name).HasMaxLength(300).IsRequired();
        builder.Property(p => p.SetCode).HasMaxLength(20).IsRequired();
        builder.Property(p => p.SetName).HasMaxLength(200).IsRequired();
        builder.Property(p => p.CollectorNumber).HasMaxLength(20).IsRequired();
        builder.Property(p => p.CollectorNumberSort).HasComputedColumnSql(CollectorNumberSortSql, stored: true);
        builder.Property(p => p.Lang).HasMaxLength(10).IsRequired();
        builder.Property(p => p.Rarity).HasMaxLength(20).IsRequired();
        builder.Property(p => p.TypeLine).HasMaxLength(300);
        builder.Property(p => p.ManaCost).HasMaxLength(100);
        builder.Property(p => p.ImageSmallUri).HasMaxLength(500);
        builder.Property(p => p.ImageNormalUri).HasMaxLength(500);
        builder.Property(p => p.ScryfallUri).HasMaxLength(500).IsRequired();
        builder.Property(p => p.RawJson).IsRequired();

        builder.Property(p => p.Finishes)
            .HasMaxLength(50)
            .IsRequired()
            .HasConversion(
                v => FinishList.ToColumn(v),
                v => FinishList.FromColumn(v),
                new ValueComparer<List<Finish>>(
                    (a, b) => a!.SequenceEqual(b!),
                    v => v.Aggregate(0, (hash, f) => HashCode.Combine(hash, f)),
                    v => v.ToList()));

        builder.HasIndex(p => p.OracleId);
        builder.HasIndex(p => new { p.SetCode, p.CollectorNumber });
    }
}

/// <summary>Stores finishes as a comma-separated list of enum names, e.g. "Nonfoil,Foil".</summary>
internal static class FinishList
{
    public static string ToColumn(List<Finish> finishes) => string.Join(',', finishes);

    public static List<Finish> FromColumn(string value) =>
        [.. value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Enum.Parse<Finish>)];
}
