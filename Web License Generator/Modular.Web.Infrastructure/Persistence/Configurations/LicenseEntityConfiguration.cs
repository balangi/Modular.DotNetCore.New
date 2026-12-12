using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modular.Web.Core.Licensing;

namespace Modular.Web.Infrastructure.Persistence.Configurations;

public sealed class LicenseEntityConfiguration : IEntityTypeConfiguration<LicenseEntity>
{
    public void Configure(EntityTypeBuilder<LicenseEntity> builder)
    {
        builder.ToTable("LicenseGeneratorLicenses");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.LicenseNumber).HasMaxLength(100).IsRequired();
        builder.Property(l => l.LicenseTokenRaw).IsRequired();
        builder.Property(l => l.EditionType).HasConversion<string>().HasMaxLength(50);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(l => l.TargetDomain).HasMaxLength(200);
        builder.Property(l => l.HardwareId).HasMaxLength(200);

        builder.HasIndex(l => l.LicenseNumber).IsUnique();
    }
}
