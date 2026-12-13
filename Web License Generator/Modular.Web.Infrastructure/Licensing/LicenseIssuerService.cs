#nullable enable
using Microsoft.EntityFrameworkCore;
using Modular.Web.Application.Licensing.Contracts;
using Modular.Web.Core.Enums;
using Modular.Web.Core.Licensing;
using Modular.Web.Infrastructure.Licensing.Generator;
using Modular.Web.Infrastructure.Persistence;

namespace Modular.Web.Infrastructure.Licensing;

public sealed class LicenseIssuerService(LicenseGeneratorDbContext dbContext, ILicenseTokenSigner tokenSigner) : ILicenseIssuerService
{
    public async Task<LicenseEntity> IssueLicenseAfterPaymentAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await dbContext.Orders
            .Include(o => o.Customer)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken)
            ?? throw new InvalidOperationException($"Order {orderId} not found.");

        if (order.Status != LicenseOrderStatus.Paid)
        {
            throw new InvalidOperationException("Cannot issue license for an unpaid order.");
        }

        var existingLicense = await dbContext.Licenses
            .FirstOrDefaultAsync(l => l.CustomerId == order.CustomerId && l.Status == LicenseStatus.Active, cancellationToken);

        if (existingLicense != null)
        {
            return existingLicense; // لایسنس فعال از قبل وجود دارد
        }

        var licenseId = Guid.NewGuid();
        var expiresAt = DateTimeOffset.UtcNow.AddYears(1); // اعتبار یک‌ساله پیش‌فرض
        var licenseNumber = $"LIC-{DateTime.UtcNow:yyyyMM}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";

        var payload = new LicensePayload
        {
            LicenseId = licenseId,
            ProductCode = order.PlanCode,
            CustomerName = order.Customer?.FullName ?? "Customer",
            LicenseType = "Standard",
            IssuedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = expiresAt,
            Features = ["CoreModule", "AdvancedReporting", order.PlanCode]
        };

        string signedToken = tokenSigner.SignTokenPayload(payload);
        string editionType = order.PlanCode.Contains("Accounting", StringComparison.OrdinalIgnoreCase) ? "Accounting" : "FederationTT";

        // استفاده از سازنده استاندارد Entity برای مقداردهی ایمن و جلوگیری از خطای Read-Only
        var licenseEntity = new LicenseEntity(
            id: licenseId,
            customerId: order.CustomerId,
            licenseNumber: licenseNumber,
            licenseTokenRaw: signedToken,
            editionType: editionType,
            status: "Active",
            issuedDate: DateTimeOffset.UtcNow,
            expiryDate: expiresAt,
            customerName: order.Customer?.FullName
        );

        dbContext.Licenses.Add(licenseEntity);

        await dbContext.SaveChangesAsync(cancellationToken);
        return licenseEntity;
    }

    public async Task<bool> RevokeLicenseAsync(Guid licenseId, string reason, CancellationToken cancellationToken = default)
    {
        var license = await dbContext.Licenses.FindAsync(new object[] { licenseId }, cancellationToken);
        if (license == null) return false;

        license.Revoke();
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
