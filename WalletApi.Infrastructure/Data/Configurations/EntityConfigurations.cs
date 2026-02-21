using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WalletApi.Domain.Entities;

namespace WalletApi.Infrastructure.Data.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Amount).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(t => t.Description).HasMaxLength(500);
        builder.HasIndex(t => new { t.WalletId, t.OccurredAt });
    }
}

public class MonthlySummaryConfiguration : IEntityTypeConfiguration<MonthlySummary>
{
    public void Configure(EntityTypeBuilder<MonthlySummary> builder)
    {
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Month).HasMaxLength(7).IsRequired(); // YYYY-MM
        builder.Property(m => m.Income).HasColumnType("decimal(18,2)");
        builder.Property(m => m.Expenses).HasColumnType("decimal(18,2)");
        builder.Property(m => m.Savings).HasColumnType("decimal(18,2)");
        builder.HasIndex(m => new { m.UserId, m.PartnerId, m.Month }).IsUnique();

        builder.HasMany(m => m.Breakdowns)
               .WithOne(b => b.MonthlySummary)
               .HasForeignKey(b => b.MonthlySummaryId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(m => m.Recommendations)
               .WithOne(r => r.MonthlySummary)
               .HasForeignKey(r => r.MonthlySummaryId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

public class CategoryBreakdownConfiguration : IEntityTypeConfiguration<CategoryBreakdown>
{
    public void Configure(EntityTypeBuilder<CategoryBreakdown> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Amount).HasColumnType("decimal(18,2)");
    }
}

public class RecommendationConfiguration : IEntityTypeConfiguration<Recommendation>
{
    public void Configure(EntityTypeBuilder<Recommendation> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Title).HasMaxLength(200);
        builder.Property(r => r.Detail).HasMaxLength(1000);
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.PartnerId).HasMaxLength(50);
        builder.Property(a => a.Action).HasMaxLength(200);
        builder.Property(a => a.MetaJson).HasColumnType("jsonb");
        builder.HasIndex(a => new { a.PartnerId, a.CreatedAt });
    }
}

public class ProviderAccountConfiguration : IEntityTypeConfiguration<ProviderAccount>
{
    public void Configure(EntityTypeBuilder<ProviderAccount> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.PartnerId).HasMaxLength(50);
        builder.Property(p => p.ExternalCustomerId).HasMaxLength(200);
        builder.Property(p => p.ExternalWalletId).HasMaxLength(200);
    }
}

public class WebhookEventConfiguration : IEntityTypeConfiguration<WebhookEvent>
{
    public void Configure(EntityTypeBuilder<WebhookEvent> builder)
    {
        builder.HasKey(w => w.Id);
        builder.Property(w => w.EventType).HasMaxLength(100);
        builder.Property(w => w.PayloadJson).HasColumnType("jsonb");
        builder.HasIndex(w => w.ReceivedAt);
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Token).HasMaxLength(500).IsRequired();
        builder.HasIndex(r => r.Token).IsUnique();
    }
}
