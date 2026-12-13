#nullable enable
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Modular.Web.Core.Enums;
using Modular.Web.Core.Licensing;
using Modular.Web.Infrastructure.Licensing.Generator;
using Modular.Web.Infrastructure.Persistence;
using Modular.Web.LicenseGenerator.ViewModels;

namespace Modular.Web.LicenseGenerator.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AuditController : Controller
{
    private readonly LicenseGeneratorDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuditController> _logger;

    public AuditController(
        LicenseGeneratorDbContext dbContext,
        IConfiguration configuration,
        ILogger<AuditController> logger)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    // GET: /Admin/Licenses
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var licenses = await _dbContext.Licenses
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

        // اصلاح CS0266: ویژگی Features از نوع IReadOnlyList<string> است، بنابراین مستقیماً آرایه/لیست رشته‌ای به آن پاس داده می‌شود
        var allowedModuleTypesList = model.AllowedModuleTypes?
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            ?? Array.Empty<string>();

        var allowedModulesList = model.AllowedModules?
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            ?? Array.Empty<string>();

        var featuresList = model.Features?
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            ?? Array.Empty<string>();

        var payload = new LicensePayload
        {
            LicenseId = licenseId,
            ProductCode = model.ProductCode ?? string.Empty,
            CustomerName = model.CustomerName ?? string.Empty,
            NationalId = model.NationalId,
            LicenseType = model.LicenseType ?? "Standard",
            IssuedAtUtc = model.IssuedAtUtc,
            ExpiresAtUtc = model.ExpiresAtUtc,
            AllowedModuleTypes = allowedModuleTypesList,
            AllowedModules = allowedModulesList,
            Features = featuresList,
            PublicKeyFingerprint = null
        };

        var privateKeyPem = _configuration["Licensing:PrivateKeyPem"]
            ?? throw new InvalidOperationException("Private key is not configured.");

        // تولید توکن امضاشده ECDSA
        string signedToken;
        try
        {
            signedToken = EcdsaLicenseTokenService.CreateToken(payload, privateKeyPem);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate ECDSA license token for {Customer}", model.CustomerName);
            ModelState.AddModelError(string.Empty, "خطا در تولید امضای دیجیتال لایسنس: " + ex.Message);
            return View(model);
        }

        // ساخت انتیتی با استفاده از سازنده کامل جهت رعایت private set فیلدها
        string licenseKey = $"LIC-{licenseId.ToString()[..8].ToUpperInvariant()}";
        Guid customerId = Guid.NewGuid();

        var entity = new LicenseEntity(
            id: licenseId,
            customerId: customerId,
            licenseNumber: licenseKey,
            licenseTokenRaw: signedToken,
            editionType: model.ProductCode ?? "Standard",
            status: nameof(LicenseStatus.Active),
            issuedDate: model.IssuedAtUtc,
            expiryDate: model.ExpiresAtUtc,
            targetDomain: null,
            hardwareId: null,
            customerName: model.CustomerName,
            signature: signedToken
        );

        _dbContext.Licenses.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Licenses/Revoke/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(Guid id, CancellationToken cancellationToken)
    {
        var license = await _dbContext.Licenses.FindAsync(new object[] { id }, cancellationToken);
        if (license != null)
        {
            license.Revoke();
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }
}
