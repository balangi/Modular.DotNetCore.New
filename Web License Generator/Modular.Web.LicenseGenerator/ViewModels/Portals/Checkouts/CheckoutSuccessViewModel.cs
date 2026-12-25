namespace Modular.Web.LicenseGenerator.ViewModels.Portals.Checkouts;

public sealed class CheckoutSuccessViewModel
{
    public Guid LicenseId { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string EditionType { get; set; } = string.Empty;
    public DateTimeOffset IssuedDate { get; set; }
    public DateTimeOffset ExpiryDate { get; set; }
    public string? TargetDomain { get; set; }
    public string? HardwareId { get; set; }
    public string TokenRaw { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
    public List<string> Features { get; set; } = new();
}

