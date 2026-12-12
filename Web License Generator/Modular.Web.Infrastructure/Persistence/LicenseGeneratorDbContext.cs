#nullable enable
using Microsoft.EntityFrameworkCore;
using Modular.Web.Core.AccessControl;
using Modular.Web.Core.Licensing;
using Modular.Web.Core.Modules;

namespace Modular.Web.Infrastructure.Persistence;

public sealed class LicenseGeneratorDbContext(DbContextOptions<LicenseGeneratorDbContext> options) : DbContext(options)
{
    public DbSet<Module> Modules => Set<Module>();
    public DbSet<License> Licenses => Set<License>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Menu> Menus => Set<Menu>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LicenseGeneratorDbContext).Assembly);
    }
}
