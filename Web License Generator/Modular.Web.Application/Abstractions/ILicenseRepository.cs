#nullable enable

using Modular.Web.Core.Enums;

namespace Modular.Web.Application.Abstractions;

public interface ILicenseRepository
{
    // متد اصلی سامانه و MenuService
    Task<LicenseRecord?> GetCurrentAsync(string? tenantId = null, CancellationToken cancellationToken = default);

    // ۱. دریافت لیست لایسنس‌های متعلق به کاربر/مشتری جاری جهت نمایش در پورتال
    Task<IReadOnlyList<UserLicenseDto>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);

    // ۲. دریافت جزئیات یک لایسنس با شناسه جهت دانلود فایل
    Task<UserLicenseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed record LicenseRecord(
    string LicenseId,
    string ProductCode,
    string CustomerName,
    DateTimeOffset ValidFrom,
    DateTimeOffset? ValidUntil,
    LicenseStatus Status,
    IReadOnlySet<string> Features,
    string? Signature = null);

public sealed record UserLicenseDto(
    Guid Id,
    string UserId,
    string LicenseNumber,
    string ProductCode,
    string CustomerName,
    DateTimeOffset IssuedDate,
    DateTimeOffset ExpiryDate,
    LicenseStatus Status,
    string TokenRaw,
    string? Signature = null);

public sealed record LicenseValidation(bool IsValid, string? FailureReason = null)
{
    public static LicenseValidation Valid { get; } = new(true);
    public static LicenseValidation Invalid(string reason) => new(false, reason);
}
