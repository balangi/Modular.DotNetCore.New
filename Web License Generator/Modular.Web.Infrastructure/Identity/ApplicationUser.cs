using Microsoft.AspNetCore.Identity;
using Modular.Web.Infrastructure.Licensing;

namespace Modular.Web.Infrastructure.Runtime.Identity;

/// <summary>Identity user with tenant scoping and optional multi-level login metadata.</summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public Guid? TenantId { get; set; }
    public string? DisplayName { get; set; }
    public string? LoginLevel { get; set; }
    public bool IsSystemUser { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastLoginAtUtc { get; set; }
    public string? CustomData { get; set; }

    public string FullName { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public int PurchasedLicenseQuota { get; set; }
    public int ActivatedLicensesCount { get; set; }
    public List<LicensePurchaseOrder> LicensePurchases { get; set; } = new();
    public List<ActivatedMachine> ActivatedLicenses { get; set; } = new();
}
