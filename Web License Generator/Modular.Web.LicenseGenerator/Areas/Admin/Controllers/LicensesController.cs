#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Modular.Web.Core.Enums;
using Modular.Web.Core.Licensing;
using Modular.Web.Infrastructure.Licensing.Generator;
using Modular.Web.Infrastructure.Persistence;
using Modular.Web.LicenseGenerator.ViewModels;

namespace Modular.Web.LicenseGenerator.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class LicensesController(
    LicenseGeneratorDbContext dbContext,
    IConfiguration configuration,
    ILogger<LicensesController> logger) : Controller
{
    // GET: /Admin/Licenses
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        // رفع CS0411: استفاده از فیلد واقعی جدول دیتابیس (IssuedDate) به همراه متد ToListAsync از EF Core
        var licenses = await dbContext.Licenses
            .OrderByDescending(l => l.IssuedDate)
            .ToListAsync(cancellationToken);

        return View(licenses);
    }

    // GET: /Admin/Licenses/Create
    [HttpGet]
    public IActionResult Create()
    {
        var model = new LicenseCreateViewModel
        {
            IssuedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddYears(1)
        };
        return View(model);
    }

    // POST: /Admin/Licenses/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LicenseCreateViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var licenseId = Guid.NewGuid();

        // رفع CS1739: مقداردهی LicensePayload از طریق Object Initializer به دلیل ساختار Init-only Properties
        var payload = new LicensePayload
        {
            LicenseId = licenseId,
            ProductCode = model.ProductCode,
            CustomerName = model.CustomerName,
            NationalId = model.NationalId,
            LicenseType = model.LicenseType,
            IssuedAtUtc = model.IssuedAtUtc,
            ExpiresAtUtc = model.ExpiresAtUtc,
            AllowedModuleTypes = model.AllowedModuleTypes?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? Array.Empty<string>(),
            AllowedModules = model.AllowedModules?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? Array.Empty<string>(),
            Features = model.Features?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? Array.Empty<string>(),
            PublicKeyFingerprint = null
        };

        var privateKeyPem = configuration["Licensing:PrivateKeyPem"] ?? throw new InvalidOperationException("Private key is not configured.");

        // تولید توکن امضاشده ECDSA
        string signedToken;
        try
        {
            signedToken = EcdsaLicenseTokenService.CreateToken(payload, privateKeyPem);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to generate ECDSA license token for {Customer}", model.CustomerName);
            ModelState.AddModelError(string.Empty, "خطا در تولید امضای دیجیتال لایسنس: " + ex.Message);
            return View(model);
        }

        var licenseNumber = $"LIC-{licenseId.ToString()[..8].ToUpper()}";
        var customerId = model.CustomerId != Guid.Empty ? model.CustomerId : Guid.NewGuid();

        // رفع خطاهای CS0200: ساخت نمونه از طریق Constructor معتبر انتیتی به جای انتساب مستقیم به پروپرتی‌های Read-Only
        var entity = new LicenseEntity(
            id: licenseId,
            customerId: customerId,
            licenseNumber: licenseNumber,
            licenseTokenRaw: signedToken,
            editionType: model.ProductCode,
            status: nameof(LicenseStatus.Active),
            issuedDate: model.IssuedAtUtc,
            expiryDate: model.ExpiresAtUtc,
            targetDomain: null,
            hardwareId: null,
            customerName: model.CustomerName,
            signature: signedToken
        );

        dbContext.Licenses.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Licenses/Revoke/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken cancellationToken)
    {
        var license = await dbContext.Licenses.FindAsync(new object[] { id }, cancellationToken);
        if (license != null)
        {
            // رفع CS0200: فراخوانی متد صریح Revoke بر روی انتیتی به جای دسترسی به private set
            license.Revoke();
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }
}
