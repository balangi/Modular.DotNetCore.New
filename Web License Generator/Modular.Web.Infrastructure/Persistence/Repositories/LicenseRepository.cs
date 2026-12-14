using Modular.Web.Application.Abstractions;
using Modular.Web.Core.Enums;

namespace Modular.Web.Infrastructure.Persistence.Repositories;

public sealed class LicenseRepository : ILicenseRepository
{
    private readonly LicenseGeneratorDbContext _context;

    public LicenseRepository(LicenseGeneratorDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// متد اصلی برای دریافت لایسنس جاری سامانه / tenant
    /// </summary>
    public async Task<LicenseRecord?> GetCurrentAsync(Guid? tenantId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Licenses.AsQueryable();

        if (!string.IsNullOrEmpty(tenantId))
        {
            // اگر TenantId به صورت رشته ذخیره یا مقایسه شود (در صورت وجود در جدول)
            query = query.Where(l => l.CustomerName == tenantId || l.CustomerId == tenantId);
        }

        var license = await query
            .OrderByDescending(l => l.IssuedDate)
            .FirstOrDefaultAsync(l => l.Status == LicenseStatus.Active, cancellationToken);

        if (license is null)
        {
            return null;
        }

        var featureCodes = license.Features?
            .Select(f => f.Code)
            .Where(c => !string.IsNullOrEmpty(c))
            .Cast<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase) ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return new LicenseRecord(
            LicenseId: license.Id.ToString(),
            ProductCode: license.ProductType.ToString(),
            CustomerName: license.CustomerName,
            ValidFrom: license.IssuedDate,
            ValidUntil: license.ExpiryDate,
            Status: license.Status,
            Features: featureCodes,
            Signature: license.Signature
        );
    }

    /// <summary>
    /// دریافت لیست لایسنس‌های متعلق به کاربر جاری جهت نمایش در پورتال مشتریان
    /// </summary>
    public async Task<IReadOnlyList<UserLicenseDto>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<UserLicenseDto>();
        }

        // انطباق شناسه کاربر (تبدیل string به Guid با توجه به نوع Guid در ApplicationUser)
        if (!Guid.TryParse(userId, out var userGuid))
        {
            return Array.Empty<UserLicenseDto>();
        }

        var licenses = await _context.Licenses
            .Where(l => l.CustomerId == userId || l.CustomerId == userGuid.ToString())
            .OrderByDescending(l => l.IssuedDate)
            .ToListAsync(cancellationToken);

        return licenses.Select(l => new UserLicenseDto(
            Id: l.Id,
            UserId: l.CustomerId ?? string.Empty,
            LicenseNumber: l.LicenseKey,
            ProductCode: l.ProductType.ToString(),
            CustomerName: l.CustomerName,
            IssuedDate: l.IssuedDate,
            ExpiryDate: l.ExpiryDate ?? l.IssuedDate.AddYears(1),
            Status: l.Status,
            TokenRaw: l.LicenseKey,
            Signature: l.Signature
        )).ToList();
    }

    /// <summary>
    /// دریافت جزئیات یک لایسنس با شناسه (Guid) جهت دانلود فایل یا بررسی
    /// </summary>
    public async Task<UserLicenseDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var l = await _context.Licenses
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (l is null)
        {
            return null;
        }

        return new UserLicenseDto(
            Id: l.Id,
            UserId: l.CustomerId ?? string.Empty,
            LicenseNumber: l.LicenseKey,
            ProductCode: l.ProductType.ToString(),
            CustomerName: l.CustomerName,
            IssuedDate: l.IssuedDate,
            ExpiryDate: l.ExpiryDate ?? l.IssuedDate.AddYears(1),
            Status: l.Status,
            TokenRaw: l.LicenseKey,
            Signature: l.Signature
        );
    }
}