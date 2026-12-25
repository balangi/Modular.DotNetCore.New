namespace Modular.Web.LicenseGenerator.ViewModels.Portals.Checkouts;

public sealed class PaymentGatewayViewModel
{
    public string TrackingCode { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string EditionType { get; set; } = string.Empty;
    public string GatewayName { get; set; } = string.Empty;
}

