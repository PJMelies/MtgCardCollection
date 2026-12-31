using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Infrastructure.Persistence.Configurations;

internal sealed class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> builder)
    {
        builder.ToTable("Cards");
        builder.HasKey(c => c.OracleId);
        builder.Property(c => c.OracleId).ValueGeneratedNever();

        builder.Property(c => c.Name).HasMaxLength(300).IsRequired();
        builder.Property(c => c.FrontName).HasMaxLength(300).IsRequired();
        builder.Property(c => c.TypeLine).HasMaxLength(300);
        builder.Property(c => c.ManaCost).HasMaxLength(100);
        builder.Property(c => c.VintageLegality).HasConversion<string>().HasMaxLength(10);
        builder.Property(c => c.LegacyLegality).HasConversion<string>().HasMaxLength(10);
        builder.Property(c => c.PremodernLegality).HasConversion<string>().HasMaxLength(10);

        builder.HasIndex(c => c.FrontName);
    }
}
