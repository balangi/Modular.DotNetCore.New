#nullable enable
using Modular.Web.Core.Enums;

namespace Modular.Web.Core.Licensing;

public sealed class LicenseOrderEntity
{
    private LicenseOrderEntity() { } // سازنده خصوصی برای EF Core

    public LicenseOrderEntity(
        Guid id,
        Guid customerId,
        string planCode,
        decimal amountToman)
    {
        if (id == Guid.Empty) throw new ArgumentException("Order Id cannot be empty.", nameof(id));
        if (customerId == Guid.Empty) throw new ArgumentException("Customer Id cannot be empty.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(planCode)) throw new ArgumentException("Plan code is required.", nameof(planCode));

        Id = id;
        CustomerId = customerId;
        PlanCode = planCode.Trim();
        AmountToman = amountToman;
        Status = LicenseOrderStatus.Pending;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public CustomerEntity Customer { get; private set; } = null!; // رابطه معکوس با مشتری

    public string PlanCode { get; private set; } = string.Empty;
    public decimal AmountToman { get; private set; }
    public LicenseOrderStatus Status { get; private set; }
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
