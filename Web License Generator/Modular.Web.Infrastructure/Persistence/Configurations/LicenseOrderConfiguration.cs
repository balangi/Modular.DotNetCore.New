using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modular.Web.Core.Licensing;

namespace Modular.Web.Infrastructure.Persistence.Configurations;

public sealed class LicenseOrderConfiguration : IEntityTypeConfiguration<LicenseOrderEntity>
{
    public void Configure(EntityTypeBuilder<LicenseOrderEntity> builder)
    {
        builder.ToTable("LicenseOrders");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.PlanCode).HasMaxLength(100).IsRequired();
        builder.Property(o => o.AmountToman).HasColumnType("decimal(18,2)").IsRequired();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(o => o.PaymentTrackingCode).HasMaxLength(100);
    }
}
