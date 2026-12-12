#nullable enable
using Microsoft.EntityFrameworkCore;
using Modular.Web.Core.Licensing;

namespace Modular.Web.Infrastructure.Persistence;

//public sealed class LicenseGeneratorDbContext(DbContextOptions<LicenseGeneratorDbContext> options) : DbContext(options)
//{
//    public DbSet<Module> Modules => Set<Module>();
//    public DbSet<LicenseEntity> Licenses => Set<LicenseEntity>();
//    public DbSet<Role> Roles => Set<Role>();
//    public DbSet<Menu> Menus => Set<Menu>();

//    protected override void OnModelCreating(ModelBuilder modelBuilder)
//    {
//        base.OnModelCreating(modelBuilder);
//        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LicenseGeneratorDbContext).Assembly);
//    }
//}

public sealed class LicenseGeneratorDbContext(DbContextOptions<LicenseGeneratorDbContext> options) : DbContext(options)
{
    public DbSet<CustomerEntity> Customers => Set<CustomerEntity>();
    public DbSet<LicenseOrderEntity> Orders => Set<LicenseOrderEntity>();
    public DbSet<LicenseEntity> Licenses => Set<LicenseEntity>();
    public DbSet<QuotaTrackingEntity> QuotaTrackings => Set<QuotaTrackingEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // اعمال تمام Fluent API configurations از همین پوشه
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LicenseGeneratorDbContext).Assembly);
    }
}