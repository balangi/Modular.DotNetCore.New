#nullable enable
using System;

namespace Modular.Web.Core.Licensing;

public sealed class LicenseEntity
{
    private LicenseEntity() { }

    public LicenseEntity(
        Guid id,
        Guid customerId,
        string licenseKey,
        string productType,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset? expiresAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("License Id cannot be empty.", nameof(id));
        if (customerId == Guid.Empty) throw new ArgumentException("Customer Id cannot be empty.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(licenseKey)) throw new ArgumentException("License Key is required.", nameof(licenseKey));

        Id = id;
        CustomerId = customerId;
        LicenseKey = licenseKey.Trim();
        ProductType = productType?.Trim() ?? string.Empty;
        IssuedAtUtc = issuedAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public CustomerEntity Customer { get; private set; } = null!; // رابطه معکوس با مشتری

    public string LicenseKey { get; private set; } = string.Empty;
    public string ProductType { get; private set; } = string.Empty;
    public DateTimeOffset IssuedAtUtc { get; private set; }
    public DateTimeOffset? ExpiresAtUtc { get; private set; }
    public bool IsActive { get; private set; }

    public void Revoke() => IsActive = false;
}
