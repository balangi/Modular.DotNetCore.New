using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modular.Infrastructure.Licensing.Generator;
using Microsoft.EntityFrameworkCore;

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
        var licenses = await dbContext.Licenses
            .OrderByDescending(l => l.IssuedAtUtc)
            .ToListAsync(cancellationToken);

        return View(licenses);
    }

    // GET: /Admin/Licenses/Create
    [HttpGet]
    public IActionResult Create()
    {
        var model = new LicenseCreateModel
        {
            IssuedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddYears(1)
        };
        return View(model);
    }

    // POST: /Admin/Licenses/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LicenseCreateModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var licenseId = Guid.NewGuid();
        var payload = new LicensePayload(
            LicenseId: licenseId,
            ProductCode: model.ProductCode,
            CustomerName: model.CustomerName,
            NationalId: model.NationalId,
            LicenseType: model.LicenseType,
            IssuedAtUtc: model.IssuedAtUtc,
            ExpiresAtUtc: model.ExpiresAtUtc,
            AllowedModuleTypes: model.AllowedModuleTypes?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [],
            AllowedModules: model.AllowedModules?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [],
            Features: model.Features?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [],
            PublicKeyFingerprint: null
        );

        var privateKeyPem = configuration["Licensing:PrivateKeyPem"] ?? throw new InvalidOperationException("Private key is missing.");

        // تولید توکن امضاشده ECDSA
        string signedToken;
        try
        {
            signedToken = EcdsaLicenseTokenService.CreateToken(payload, privateKeyPem);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to generate ECDSA license token for {Customer}", model.CustomerName);
            ModelState.AddModelError("", "خطا در تولید امضای دیجیتال لایسنس: " + ex.Message);
            return View(model);
        }

        var entity = new Core.Licensing.LicenseEntity
        {
            Id = licenseId,
            LicenseKey = $"LIC-{licenseId.ToString()[..8].ToUpper()}",
            CustomerName = model.CustomerName,
            ProductType = model.ProductCode,
            IssuedDate = model.IssuedAtUtc,
            ExpiryDate = model.ExpiresAtUtc,
            Status = Core.Enums.LicenseStatus.Active,
            Signature = signedToken
        };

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
            license.Status = Core.Enums.LicenseStatus.Revoked;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }
}

public sealed class LicenseCreateModel
{
    public string ProductCode { get; set; } = "EnterpriseAccounting";
    public string CustomerName { get; set; } = string.Empty;
    public string? NationalId { get; set; }
    public string LicenseType { get; set; } = "Commercial";
    public DateTimeOffset IssuedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public string? AllowedModuleTypes { get; set; }
    public string? AllowedModules { get; set; }
    public string? Features { get; set; }
}
