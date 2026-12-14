#nullable enable
namespace Modular.Web.LicenseGenerator.ViewModels;

public sealed class LicenseAuditItemViewModel
{
    public Guid Id { get; set; }
    public Guid? LicenseId { get; set; }
    public string? LicenseNumber { get; set; }
    public string? CustomerName { get; set; }
    public string EventType { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
    public string? FailureReason { get; set; }
    public string? HardwareId { get; set; }
    public string? TargetDomain { get; set; }
    public string? ClientIp { get; set; }
    public DateTimeOffset TimestampUtc { get; set; }
}
