using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modular.Web.Core.Licensing;

namespace Modular.Web.Infrastructure.Persistence.Configurations;

public sealed class QuotaTrackingConfiguration : IEntityTypeConfiguration<QuotaTrackingEntity>
{
    public void Configure(EntityTypeBuilder<QuotaTrackingEntity> builder)
    {
        builder.ToTable("QuotaTrackings");
        builder.HasKey(q => q.Id);

        builder.Property(q => q.MetricKey).HasMaxLength(100).IsRequired();
        builder.HasIndex(q => new { q.LicenseId, q.MetricKey }).IsUnique();
    }
}
