#nullable enable
using Modular.Web.Core.Enums;

namespace Modular.Web.Core.Licensing;

public sealed class LicenseEntity
{
    public LicenseEntity() { } // سازنده بدون پارامتر مورد نیاز EF Core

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
        string? signature = null,
        HashSet<string>? features = null)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("License Id cannot be empty.", nameof(id));

        if (customerId == Guid.Empty)
            throw new ArgumentException("Customer Id cannot be empty.", nameof(customerId));

        if (string.IsNullOrWhiteSpace(licenseNumber))
            throw new ArgumentException("License Number cannot be empty.", nameof(licenseNumber));

        if (string.IsNullOrWhiteSpace(licenseTokenRaw))
            throw new ArgumentException("License Token cannot be empty.", nameof(licenseTokenRaw));

        Id = id;
        CustomerId = customerId;
        LicenseNumber = licenseNumber.Trim();
        LicenseKey = LicenseNumber;
        LicenseTokenRaw = licenseTokenRaw.Trim();
        EditionType = string.IsNullOrWhiteSpace(editionType) ? "Standard" : editionType.Trim();
        ProductType = EditionType;
        Status = ParseStatus(status);
        IssuedDate = issuedDate;
        ExpiryDate = expiryDate;
        TargetDomain = targetDomain?.Trim();
        HardwareId = hardwareId?.Trim();
        CustomerName = customerName?.Trim() ?? string.Empty;
        Signature = signature?.Trim();
        IsActive = Status == LicenseStatus.Active;
        Features = features ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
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

    // پراپرتی کمکی جهت سازگاری کامل با کدهای کلاینت یا فراخوانی‌های احتمالی
    public DateTimeOffset IssuedAtUtc => IssuedDate;
    public DateTimeOffset ExpiresAtUtc => ExpiryDate;

    // لیست کدهای فیچرهای فعال لایسنس
    public HashSet<string>? Features { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // متد عمومی برای تغییر وضعیت
    public void SetStatus(LicenseStatus newStatus)
    {
        Status = newStatus;
        IsActive = newStatus == LicenseStatus.Active;
    }

    public void Revoke()
    {
        IsActive = false;
        Status = LicenseStatus.Revoked;
    }

    public void UpdateToken(string tokenRaw, string? signature = null)
    {
        if (string.IsNullOrWhiteSpace(tokenRaw))
            throw new ArgumentException("Token cannot be empty.", nameof(tokenRaw));

        LicenseTokenRaw = tokenRaw.Trim();

        if (!string.IsNullOrWhiteSpace(signature))
        {
            Signature = signature.Trim();
        }
    }

    private static LicenseStatus ParseStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
            return LicenseStatus.Active;

        return Enum.TryParse<LicenseStatus>(status.Trim(), ignoreCase: true, out var parsedStatus)
            ? parsedStatus
            : throw new ArgumentException(
                $"'{status}' is not a valid license status.",
                nameof(status));
    }
}
