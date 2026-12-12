#nullable enable
using Modular.Web.Core.Enums;

namespace Modular.Web.Core.Licensing;

public sealed class LicenseEntity
{
    private LicenseEntity() { } // سازنده خصوصی مورد نیاز EF Core

    // سازنده کامل برای ژنراتور و ثبت لایسنس
    public LicenseEntity(
        Guid id,
        Guid customerId,
        string licenseNumber,
        string licenseTokenRaw,
        string editionType,
        string status,
        DateTimeOffset issuedDate,
        DateTimeOffset expiryDate,
        string? targetDomain = null,
        string? hardwareId = null,
        string? customerName = null,
        string? signature = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("License Id cannot be empty.", nameof(id));
        if (customerId == Guid.Empty) throw new ArgumentException("Customer Id cannot be empty.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(licenseNumber)) throw new ArgumentException("License Number is required.", nameof(licenseNumber));
        if (string.IsNullOrWhiteSpace(licenseTokenRaw)) throw new ArgumentException("License Token is required.", nameof(licenseTokenRaw));

        Id = id;
        CustomerId = customerId;
        LicenseNumber = licenseNumber.Trim();
        LicenseKey = LicenseNumber;
        LicenseTokenRaw = licenseTokenRaw.Trim();
        EditionType = string.IsNullOrWhiteSpace(editionType) ? "Standard" : editionType.Trim();
        ProductType = EditionType;
        Status = string.IsNullOrWhiteSpace(status) ? "Active" : status.Trim();
        IssuedDate = issuedDate;
        ExpiryDate = expiryDate;
        TargetDomain = targetDomain?.Trim();
        HardwareId = hardwareId?.Trim();
        CustomerName = customerName?.Trim() ?? string.Empty;
        Signature = signature?.Trim();
        IsActive = true;
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public CustomerEntity Customer { get; private set; } = null!;

    public string LicenseNumber { get; private set; } = string.Empty;
    public string LicenseKey { get; private set; } = string.Empty;
    public string EditionType { get; private set; } = string.Empty;
    public string ProductType { get; private set; } = string.Empty;
    public string LicenseTokenRaw { get; private set; } = string.Empty;
    public LicenseStatus Status { get; private set; } = LicenseStatus.Active;
    public string? TargetDomain { get; private set; }
    public string? HardwareId { get; private set; }
    public string CustomerName { get; private set; } = string.Empty;
    public string? Signature { get; private set; }
    public DateTimeOffset IssuedDate { get; private set; }
    public DateTimeOffset ExpiryDate { get; private set; }
    public bool IsActive { get; private set; } = true;

    // متدهای عمومی برای تغییر وضعیت و به‌روزرسانی (جهت رفع خطای Read-Only بودن)
    public void SetStatus(LicenseStatus newStatus)
    {
        if (string.IsNullOrWhiteSpace(newStatus)) return;
        Status = newStatus;
        IsActive = !Status.Equals("Revoked", StringComparison.OrdinalIgnoreCase) &&
                   !Status.Equals("Expired", StringComparison.OrdinalIgnoreCase);
    }

    public void Revoke()
    {
        IsActive = false;
        Status = LicenseStatus.Revoked;
    }

    public void UpdateToken(string tokenRaw, string? signature = null)
    {
        if (string.IsNullOrWhiteSpace(tokenRaw)) throw new ArgumentException("Token cannot be empty.", nameof(tokenRaw));
        LicenseTokenRaw = tokenRaw.Trim();
        if (!string.IsNullOrWhiteSpace(signature))
        {
            Signature = signature.Trim();
        }
    }
}
