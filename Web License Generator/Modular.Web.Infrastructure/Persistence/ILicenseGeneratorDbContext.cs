using Microsoft.EntityFrameworkCore;
using Modular.Web.Core.AccessControl;
using Modular.Web.Core.Licensing;
using Modular.Web.Core.Modules;
using Modular.Web.Infrastructure.Identity;
using Modular.Web.Infrastructure.Licensing;

namespace Modular.Web.Infrastructure.Persistence; // یا فضای نام دلخواه شما

public interface ILicenseGeneratorDbContext
{
    DbSet<Plan> Plans { get; }
    DbSet<Module> Modules { get; }
    DbSet<CustomerEntity> Customers { get; }
    DbSet<LicenseOrderEntity> Orders { get; }
    DbSet<LicenseEntity> Licenses { get; }
    DbSet<QuotaTrackingEntity> QuotaTrackings { get; }
    DbSet<GeneratorUserAccount> Users { get; }
    DbSet<LicensePurchaseOrder> Purchases { get; }
    DbSet<Role> Roles { get; }
    DbSet<AccessLevel> AccessLevels { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
