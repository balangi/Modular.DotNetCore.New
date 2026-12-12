namespace Modular.Web.LicenseGenerator.ViewModels;

public sealed class CheckoutViewModel
{
    public string PlanCode { get; set; } = string.Empty;
    public string PlanTitle { get; set; } = string.Empty;
    public decimal PriceToman { get; set; }
    public string? TargetDomain { get; set; }
    public string? HardwareId { get; set; }
}