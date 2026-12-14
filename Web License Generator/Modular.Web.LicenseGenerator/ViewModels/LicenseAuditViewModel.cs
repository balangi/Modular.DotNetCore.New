#nullable enable
namespace Modular.Web.LicenseGenerator.ViewModels;

public sealed class LicenseAuditFilterViewModel
{
    public string? LicenseNumber { get; set; }
    public string? HardwareId { get; set; }
    public string? TargetDomain { get; set; }
    public string? EventType { get; set; } // e.g. "ValidationSuccess", "ValidationFailed", "TamperedSignature", "Expired"
    public bool? IsSuccess { get; set; }
    public DateTime? FromDateUtc { get; set; }
    public DateTime? ToDateUtc { get; set; }

    public IReadOnlyList<LicenseAuditItemViewModel> Items { get; set; } = Array.Empty<LicenseAuditItemViewModel>();
}
