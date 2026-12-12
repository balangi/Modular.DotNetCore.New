using Modular.Web.Core.Enums;

namespace Modular.Web.Core.Licensing;

public sealed class LicenseOrderEntity
{
    private LicenseOrderEntity() { } // سازنده خصوصی برای EF Core

    public LicenseOrderEntity(
        Guid id,
        string planCode,
        decimal amountToman,
        string customerName,
        string customerEmail,
        string customerPhoneNumber)
    {
        if (id == Guid.Empty) throw new ArgumentException("Order Id cannot be empty.", nameof(id));
        if (string.IsNullOrWhiteSpace(planCode)) throw new ArgumentException("Plan code is required.", nameof(planCode));

        Id = id;
        PlanCode = planCode.Trim();
        AmountToman = amountToman;
        CustomerName = customerName?.Trim() ?? string.Empty;
        CustomerEmail = customerEmail?.Trim() ?? string.Empty;
        CustomerPhoneNumber = customerPhoneNumber?.Trim() ?? string.Empty;
        Status = LicenseOrderStatus.Pending;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string PlanCode { get; private set; } = string.Empty;
    public decimal AmountToman { get; private set; }
    public LicenseOrderStatus Status { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;
    public string CustomerEmail { get; private set; } = string.Empty;
    public string CustomerPhoneNumber { get; private set; } = string.Empty;
    public string? PaymentTrackingCode { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? PaidAtUtc { get; private set; }

    public void MarkAsPaid(string trackingCode)
    {
        Status = LicenseOrderStatus.Paid;
        PaymentTrackingCode = trackingCode?.Trim();
        PaidAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkAsFailed()
    {
        Status = LicenseOrderStatus.Failed;
    }
}
