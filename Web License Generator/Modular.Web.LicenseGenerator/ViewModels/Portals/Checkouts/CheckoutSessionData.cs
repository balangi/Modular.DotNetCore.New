namespace Modular.Web.LicenseGenerator.ViewModels.Portals.Checkouts;

public sealed class CheckoutSessionData
{
    public string TrackingCode { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string EditionType { get; set; } = string.Empty;
    public int DurationMonths { get; set; }
    public string? TargetDomain { get; set; }
    public string? HardwareId { get; set; }
    public decimal Amount { get; set; }
    public List<string> SelectedFeatures { get; set; } = new();
}

