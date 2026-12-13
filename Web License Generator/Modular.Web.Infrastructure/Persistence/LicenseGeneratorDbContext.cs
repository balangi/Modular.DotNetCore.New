#nullable enable
using Microsoft.EntityFrameworkCore;
using Modular.Web.Core.AccessControl;
using Modular.Web.Core.Licensing;
using Modular.Web.Core.Modules;
using Modular.Web.Infrastructure.Identity;
using Modular.Web.Infrastructure.Licensing;

namespace Modular.Web.Infrastructure.Persistence;

public sealed class LicenseGeneratorDbContext(DbContextOptions<LicenseGeneratorDbContext> options)
    : DbContext(options), ILicenseGeneratorDbContext
{
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<Module> Modules => Set<Module>();
    public DbSet<CustomerEntity> Customers => Set<CustomerEntity>();
    public DbSet<LicenseOrderEntity> Orders => Set<LicenseOrderEntity>();
    public DbSet<LicenseEntity> Licenses => Set<LicenseEntity>();
    public DbSet<QuotaTrackingEntity> QuotaTrackings => Set<QuotaTrackingEntity>();
    public DbSet<GeneratorUserAccount> Users => Set<GeneratorUserAccount>();
    public DbSet<LicensePurchaseOrder> Purchases => Set<LicensePurchaseOrder>();
    public DbSet<AccessLevel> AccessLevels => Set<AccessLevel>();
    public DbSet<Role> Roles => Set<Role>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // اعمال تمام Fluent API configurations از همین پوشه
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LicenseGeneratorDbContext).Assembly);
    }
}
