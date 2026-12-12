using Microsoft.EntityFrameworkCore;
using Modular.Web.Application.Licensing.Contracts;
using Modular.Web.Core.Licensing;
using Modular.Web.Infrastructure.Persistence;

namespace Modular.Web.Infrastructure.Licensing;

public sealed class LicenseIssuerService(
    LicenseGeneratorDbContext dbContext,
    ILicenseTokenSigner tokenSigner) : ILicenseIssuerService
{
    public async Task<License> IssueLicenseAfterPaymentAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Orders
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new InvalidOperationException($"Order {orderId} not found.");

        if (order.Status != OrderStatus.Paid)
        {
            throw new InvalidOperationException("Cannot issue license for an unpaid order.");
        }

        var existingLicense = await dbContext.Licenses
            .FirstOrDefaultAsync(l => l.CustomerId == order.CustomerId && l.Status == Core.Enums.LicenseStatus.Active, cancellationToken);

        if (existingLicense != null)
        {
            return existingLicense; // لایسنس فعال از قبل وجود دارد
        }

        var licenseId = Guid.NewGuid();
        var expiresAt = DateTimeOffset.UtcNow.AddYears(1); // اعتبار یکساله پیش‌فرض

        var payload = new LicensePayload(
            LicenseId: licenseId.ToString(),
            HardwareId: null,
            Domain: null,
            ExpiresAtUtc: expiresAt,
            Features: ["CoreModule", "AdvancedReporting", order.PlanCode],
            QuotaLimits: new Dictionary<string, int> { { "MaxUsers", 20 }, { "MaxTransactions", 5000 } }
        );

        string signedToken = tokenSigner.SignTokenPayload(payload);

        var licenseEntity = new LicenseEntity
        {
            Id = licenseId,
            CustomerId = order.CustomerId,
            LicenseNumber = $"LIC-{DateTime.UtcNow:yyyyMM}-{Guid.NewGuid():N[..6].ToUpper()}",
            LicenseTokenRaw = signedToken,
            EditionType = order.PlanCode.Contains("Accounting") ? Core.Enums.EditionType.Accounting : Core.Enums.EditionType.FederationTT,
            Status = Core.Enums.LicenseStatus.Active,
            IssuedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = expiresAt
        };

        dbContext.Licenses.Add(licenseEntity);

        // ثبت سهمیه‌های اولیه در جدول پیگیری
        dbContext.QuotaTrackings.Add(new QuotaTrackingEntity { LicenseId = licenseId, MetricKey = "MaxUsers", MaxAllowed = 20, CurrentUsage = 0 });
        dbContext.QuotaTrackings.Add(new QuotaTrackingEntity { LicenseId = licenseId, MetricKey = "MaxTransactions", MaxAllowed = 5000, CurrentUsage = 0 });

        await dbContext.SaveChangesAsync(cancellationToken);
        return licenseEntity;
    }

    public async Task<bool> RevokeLicenseAsync(Guid licenseId, string reason, CancellationToken cancellationToken = default)
    {
        var license = await dbContext.Licenses.FindAsync(new object[] { licenseId }, cancellationToken);
        if (license == null) return false;

        license.Status = Core.Enums.LicenseStatus.Revoked;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
