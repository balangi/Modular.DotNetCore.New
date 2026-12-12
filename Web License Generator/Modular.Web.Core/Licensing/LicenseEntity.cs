#nullable enable
using System;

namespace Modular.Web.Core.Licensing;

public sealed class LicenseEntity
{
    private LicenseEntity() { } // سازنده خصوصی مورد نیاز EF Core

    // ۱. سازنده کامل برای ژنراتور لایسنس و سناریوهای پیشرفته
    public LicenseEntity(
        Guid id,
        Guid customerId,
        string licenseNumber,
        string licenseTokenRaw,
        string editionType,
        string status,
        DateTimeOffset issuedDate,
        DateTimeOffset? expiryDate,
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
        LicenseKey = LicenseNumber; // همگام با کلید لایسنس
        LicenseTokenRaw = licenseTokenRaw.Trim();
        EditionType = string.IsNullOrWhiteSpace(editionType) ? "Standard" : editionType.Trim();
        ProductType = EditionType; // همگام با نوع محصول
        Status = string.IsNullOrWhiteSpace(status) ? "Active" : status.Trim();
        IssuedDate = issuedDate;
        ExpiryDate = expiryDate;
        TargetDomain = targetDomain?.Trim();
        HardwareId = hardwareId?.Trim();
        CustomerName = customerName?.Trim() ?? string.Empty;
        Signature = signature?.Trim();
        IsActive = true;
    }

    // ۲. سازنده جایگزین برای سازگاری کامل با LicenseConfiguration و ثبت سریع
    public LicenseEntity(
        Guid id,
        Guid customerId,
        string licenseKey,
        string customerName,
        string productType,
        string status,
        string? signature,
        DateTimeOffset issuedDate,
        DateTimeOffset? expiryDate)
        : this(
            id: id,
            customerId: customerId,
            licenseNumber: licenseKey,
            licenseTokenRaw: signature ?? licenseKey,
            editionType: productType,
            status: status,
            issuedDate: issuedDate,
            expiryDate: expiryDate,
            targetDomain: null,
            hardwareId: null,
            customerName: customerName,
            signature: signature)
    {
    }

    // کلید اصلی و روابط
    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public CustomerEntity Customer { get; private set; } = null!; // رابطه با مشتری

    // پراپرتی‌های هماهنگ‌شده با LicenseConfiguration و LicenseEntityConfiguration
    public string LicenseNumber { get; private set; } = string.Empty;
    public string LicenseKey { get; private set; } = string.Empty;

    public string EditionType { get; private set; } = string.Empty;
    public string ProductType { get; private set; } = string.Empty;

    public string LicenseTokenRaw { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public string? TargetDomain { get; private set; }
    public string? HardwareId { get; private set; }

    public string CustomerName { get; private set; } = string.Empty;
    public string? Signature { get; private set; }
    public DateTimeOffset IssuedDate { get; private set; }
    public DateTimeOffset? ExpiryDate { get; private set; }
    public bool IsActive { get; private set; } = true;

    // متدهای رفتاری دامنه (Domain Methods)
    public void Revoke()
    {
        IsActive = false;
        Status = "Revoked";
    }

    public void UpdateStatus(string newStatus)
    {
        if (string.IsNullOrWhiteSpace(newStatus)) return;
        Status = newStatus.Trim();
        if (Status.Equals("Revoked", StringComparison.OrdinalIgnoreCase) ||
            Status.Equals("Expired", StringComparison.OrdinalIgnoreCase))
        {
            IsActive = false;
        }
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
