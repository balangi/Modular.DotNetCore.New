namespace Modular.Web.LicenseGenerator.ViewModels.Portals.Checkouts;

public sealed class CheckoutInvoiceViewModel
{
    public string TrackingCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string EditionType { get; set; } = string.Empty;
    public int DurationMonths { get; set; }
    public string? TargetDomain { get; set; }
    public decimal Amount { get; set; }
    public List<PaymentGatewayOption> AvailableGateways { get; set; } = new();
}

