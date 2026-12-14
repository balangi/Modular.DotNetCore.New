#nullable enable
namespace Modular.Web.Infrastructure.Persistence;

public class LicenseValidationLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? LicenseId { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public string EventType { get; set; } = "Validation"; // ValidationSuccess, TamperedSignature, Expired, HardwareMismatch
    public bool IsSuccess { get; set; }
    public string? FailureReason { get; set; }
    public string? HardwareId { get; set; }
    public string? TargetDomain { get; set; }
    public string? ClientIp { get; set; }
    public DateTimeOffset TimestampUtc { get; set; } = DateTimeOffset.UtcNow;
}
