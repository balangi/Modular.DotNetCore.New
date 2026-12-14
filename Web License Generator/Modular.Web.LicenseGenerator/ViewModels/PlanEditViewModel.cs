#nullable enable

namespace Modular.Web.LicenseGenerator.ViewModels;

public sealed class PlanEditViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationDays { get; set; } = 365;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
