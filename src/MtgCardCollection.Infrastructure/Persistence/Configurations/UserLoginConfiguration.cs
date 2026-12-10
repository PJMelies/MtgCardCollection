using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MtgCardCollection.Core.Entities;

namespace MtgCardCollection.Infrastructure.Persistence.Configurations;

internal sealed class UserLoginConfiguration : IEntityTypeConfiguration<UserLogin>
{
    public void Configure(EntityTypeBuilder<UserLogin> builder)
    {
        builder.ToTable("UserLogins");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Provider).HasMaxLength(50).IsRequired();
        builder.Property(l => l.ProviderKey).HasMaxLength(200).IsRequired();
        builder.HasIndex(l => new { l.Provider, l.ProviderKey }).IsUnique();
    }
}
