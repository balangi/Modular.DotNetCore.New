namespace Modular.Web.LicenseGenerator.ViewModels;

public sealed class LicenseCreateViewModel
{
    public string ProductCode { get; set; } = "EnterpriseAccounting";
    public Guid CustomerId { get; set; } = Guid.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? NationalId { get; set; }
    public string LicenseType { get; set; } = "Commercial";
    public DateTimeOffset IssuedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public string? AllowedModuleTypes { get; set; }
    public string? AllowedModules { get; set; }
    public string? Features { get; set; }
}
