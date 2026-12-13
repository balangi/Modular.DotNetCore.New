#nullable enable
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Modular.Web.Core.AccessControl;

namespace Modular.Web.Infrastructure.Persistence.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(128).IsRequired();
        builder.Property(x => x.NormalizedName).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000);

        // اگر AccessLevel به عنوان یک رابطه (Navigation Property) به جدول AccessLevels وصل است:
        builder.HasOne(x => x.AccessLevel)
             .WithMany()
             .HasForeignKey("AccessLevelId") // یا فیلد کلید خارجی مرتبط در صورت وجود
             .IsRequired()
             .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.IsSystemRole).IsRequired();

        builder.HasIndex(x => x.NormalizedName).IsUnique();
    }
}