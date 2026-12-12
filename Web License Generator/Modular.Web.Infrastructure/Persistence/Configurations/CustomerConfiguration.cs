#nullable enable
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modular.Web.Core.Licensing;

namespace Modular.Web.Infrastructure.Persistence.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<CustomerEntity>
{
    public void Configure(EntityTypeBuilder<CustomerEntity> builder)
    {
        builder.ToTable("Customers");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.FullName).HasMaxLength(150).IsRequired();
        builder.Property(c => c.Email).HasMaxLength(150).IsRequired();
        builder.Property(c => c.PhoneNumber).HasMaxLength(20);
        builder.Property(c => c.NationalId).HasMaxLength(20);
        builder.Property(c => c.CompanyName).HasMaxLength(200);

        // تنظیم دسترسی به backing field برای کالکشن‌های خواندنی
        builder.Metadata.FindNavigation(nameof(CustomerEntity.Orders))?
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.Metadata.FindNavigation(nameof(CustomerEntity.Licenses))?
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        // رابطه یک به چند با سفارشات
        builder.HasMany(c => c.Orders)
               .WithOne(o => o.Customer)
               .HasForeignKey(o => o.CustomerId)
               .OnDelete(DeleteBehavior.Cascade);

        // رابطه یک به چند با لایسنس‌ها
        builder.HasMany(c => c.Licenses)
               .WithOne(l => l.Customer)
               .HasForeignKey(l => l.CustomerId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
