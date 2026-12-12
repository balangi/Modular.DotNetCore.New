namespace Modular.Web.Core.Licensing;

public sealed class QuotaTrackingEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LicenseId { get; set; }
    public string MetricKey { get; set; } = string.Empty; // مثلا MaxUsers یا MaxTransactions
    public int CurrentUsage { get; set; } = 0;
    public int MaxAllowed { get; set; } = 0;
    public DateTimeOffset LastUpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
}
