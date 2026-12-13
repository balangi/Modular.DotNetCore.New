using Microsoft.AspNetCore.Identity;

namespace Modular.Web.Infrastructure.Runtime.Identity;

/// <summary>Tenant-aware role with a hierarchical access level.</summary>
public class ApplicationRole : IdentityRole<Guid>
{
    // سازنده بدون پارامتر (مورد نیاز EF Core)
    public ApplicationRole() : base()
    {
    }

    // سازنده‌ای که نام نقش را می‌گیرد (مورد نیاز Seeder و ساخت نقش جدید)
    public ApplicationRole(string roleName) : base(roleName)
    {
    }

    public Guid? TenantId { get; set; }
    public string? DisplayName { get; set; }
    public int AccessLevel { get; set; }
    public bool IsSystemRole { get; set; }
    public string? CustomData { get; set; }
}
