using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WalletApi.Domain.Entities;

namespace WalletApi.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Email).HasMaxLength(300).IsRequired();
        // Multi-tenant: el mismo email puede existir en distintos partners,
        // la unicidad es por (Email, PartnerId)
        builder.HasIndex(u => new { u.Email, u.PartnerId }).IsUnique()
               .HasDatabaseName("IX_Users_Email_PartnerId");
        builder.Property(u => u.PasswordHash).IsRequired();
        builder.Property(u => u.PartnerId).HasMaxLength(50).IsRequired();

        builder.HasOne(u => u.Partner)
               .WithMany(p => p.Users)
               .HasForeignKey(u => u.PartnerId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(u => u.RefreshTokens)
               .WithOne(rt => rt.User)
               .HasForeignKey(rt => rt.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
