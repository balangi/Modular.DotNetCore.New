#nullable enable
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Modular.Web.Core.AccessControl;
using Modular.Web.Core.Licensing;
using Modular.Web.Core.Modules;
using Modular.Web.Infrastructure.Licensing;
using Modular.Web.Infrastructure.Runtime.Identity;

namespace Modular.Web.Infrastructure.Persistence;

public sealed class LicenseGeneratorDbContext(DbContextOptions<LicenseGeneratorDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options), ILicenseGeneratorDbContext
{
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<Module> Modules => Set<Module>();
    public DbSet<CustomerEntity> Customers => Set<CustomerEntity>();
    public DbSet<LicenseOrderEntity> Orders => Set<LicenseOrderEntity>();
    public DbSet<LicenseEntity> Licenses => Set<LicenseEntity>();
    public DbSet<QuotaTrackingEntity> QuotaTrackings => Set<QuotaTrackingEntity>();
    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<LicensePurchaseOrder> Purchases => Set<LicensePurchaseOrder>();
    public DbSet<AccessLevel> AccessLevels => Set<AccessLevel>();
    public DbSet<ApplicationRole> Roles => Set<ApplicationRole>();
    public DbSet<LicenseValidationLog> LicenseValidationLogs => Set<LicenseValidationLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // اعمال تمام کانفیگ‌های Fluent API
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LicenseGeneratorDbContext).Assembly);
    }
}
