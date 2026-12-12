#nullable enable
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
        builder.Property(l => l.Id).ValueGeneratedNever();

        // پراپرتی‌های هسته ژنراتور
        builder.Property(l => l.LicenseNumber).HasMaxLength(100).IsRequired();
        builder.Property(l => l.LicenseTokenRaw).IsRequired();
        builder.Property(l => l.EditionType).HasMaxLength(50).IsRequired();
        builder.Property(l => l.Status).HasMaxLength(50).IsRequired();
        builder.Property(l => l.TargetDomain).HasMaxLength(200);
        builder.Property(l => l.HardwareId).HasMaxLength(200);

        // پراپرتی‌های تکمیلی و اطلاعات لایسنس
        builder.Property(l => l.CustomerName).HasMaxLength(256);
        builder.Property(l => l.Signature).HasMaxLength(4096);
        builder.Property(l => l.IssuedDate).IsRequired();
        builder.Property(l => l.ExpiryDate);
        builder.Property(l => l.IsActive).IsRequired();

        // ایندکس‌های منحصر‌به‌فرد و عملکردی
        builder.HasIndex(l => l.LicenseNumber).IsUnique();
        builder.HasIndex(l => new { l.Status, l.ExpiryDate });

        // رابطه با جدول مشتریان (Customers)
        builder.HasOne(l => l.Customer)
               .WithMany(c => c.Licenses)
               .HasForeignKey(l => l.CustomerId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
