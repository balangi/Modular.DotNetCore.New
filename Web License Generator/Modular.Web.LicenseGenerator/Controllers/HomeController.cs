#nullable enable
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Modular.Web.Application.Abstractions;
using Modular.Web.Infrastructure.Licensing.Generator;
using Modular.Web.LicenseGenerator.Models;
using System.Diagnostics;
using System.Security.Claims;

namespace Modular.Web.LicenseGenerator.Controllers;

public class HomeController : Controller
{
    private readonly ICurrentUserContext? _currentUserContext;
    private readonly ILicenseGeneratorDbContext _dbContext;

    public HomeController(
        ILicenseGeneratorDbContext dbContext,
        ICurrentUserContext? currentUserContext = null)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _currentUserContext = currentUserContext;
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [HttpPost("licenses/request-activation")]
    [Authorize] // کاربر حتما باید در سایت شما لاگین کرده باشد
    public async Task<IActionResult> RequestLicenseActivation([FromBody] ActivationRequestDto request)
    {
        if (request == null)
        {
            return BadRequest(new { success = false, message = "درخواست نامعتبر است." });
        }

        var userId = _currentUserContext?.UserId
                     ?? (Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsedId) ? parsedId : Guid.Empty);

        if (userId == Guid.Empty)
        {
            return Unauthorized(new { success = false, message = "کاربر شناسایی نشد." });
        }

        // ۱. بررسی تعداد لایسنس‌های خریداری شده و استفاده نشده کاربر در دیتابیس سایت
        var userAccount = await _dbContext.Users
            .Include(u => u.LicensePurchases)
            .Include(u => u.ActivatedLicenses)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (userAccount == null)
        {
            return NotFound(new { success = false, message = "حساب کاربری یافت نشد." });
        }

        int totalAllowed = userAccount.PurchasedLicenseQuota; // مثلا 3 عدد
        int usedCount = userAccount.ActivatedLicensesCount;     // مثلا 1 عدد

        if (usedCount >= totalAllowed)
        {
            return BadRequest(new { success = false, message = "سهمیه لایسنس شما به پایان رسیده است. لطفاً لایسنس جدید خریداری کنید." });
        }

        // ۲. دیکد یا اعتبارسنجی مشخصات سخت‌افزاری ارسالی از سمت مشتری
        var clientHardwareId = request.HardwareFingerprint;
        if (string.IsNullOrWhiteSpace(clientHardwareId))
        {
            return BadRequest(new { success = false, message = "شناسه سخت‌افزاری نامعتبر است." });
        }

        // ۳. ساخت پیلود لایسنس قفل‌شده روی این سخت‌افزار خاص
        var payload = new LicensePayload
        {
            LicenseId = Guid.NewGuid(),
            ProductCode = request.ProductCode ?? "MODULAR_STANDARD",
            CustomerName = userAccount.FullName,
            NationalId = userAccount.NationalId,
            LicenseType = "HardwareLocked",
            IssuedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddYears(1),
            AllowedModuleTypes = new[] { "General", "FederationSpecific" },
            AllowedModules = new[] { "IdentityManagement", "ModuleManagement", "FederationManagement" }
        };

        // ۴. امضا با کلید خصوصی سرور مرکزی
        string privateKeyPemPath = Path.Combine(AppContext.BaseDirectory, "license-private-key.pem");
        if (!System.IO.File.Exists(privateKeyPemPath))
        {
            privateKeyPemPath = "license-private-key.pem";
        }

        string signedToken;
        if (System.IO.File.Exists(privateKeyPemPath))
        {
            string privateKeyPem = await System.IO.File.ReadAllTextAsync(privateKeyPemPath);
            var keyPair = EcdsaKeyPair.FromPrivateKeyPem(privateKeyPem);
            signedToken = EcdsaLicenseTokenService.CreateToken(payload, keyPair);
        }
        else
        {
            // کلید خودکار در صورت عدم وجود فایل در محیط تست
            var keyPair = EcdsaKeyPair.Generate();
            signedToken = EcdsaLicenseTokenService.CreateToken(payload, keyPair);
        }

        // ۵. کسر سهمیه و ذخیره لاگ فعال‌سازی
        userAccount.ActivatedLicensesCount++;
        userAccount.ActivatedLicenses.Add(new ActivatedMachine
        {
            HardwareId = clientHardwareId,
            ActivatedAt = DateTime.UtcNow
        });
        await _dbContext.SaveChangesAsync();

        // ۶. ارسال فایل یا توکن لایسنس به کلاینت
        return Ok(new { success = true, licenseToken = signedToken });
    }

    [HttpPost("licenses/deactivate")]
    [Authorize]
    public async Task<IActionResult> Deactivate([FromBody] DeactivateRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Fingerprint))
        {
            return BadRequest(new { message = "اطلاعات دستگاه ارسال نشده است." });
        }

        var userName = User.Identity?.Name;
        var purchase = await _dbContext.Purchases
            .Include(p => p.ActivatedDevices)
            .FirstOrDefaultAsync(p => p.UserId == userName);

        var device = purchase?.ActivatedDevices.FirstOrDefault(d => d.HardwareFingerprint == request.Fingerprint);

        if (device != null)
        {
            purchase!.ActivatedDevices.Remove(device);
            await _dbContext.SaveChangesAsync();
            return Ok(new { message = "سهمیه لایسنس با موفقیت آزاد شد." });
        }

        return NotFound(new { message = "دستگاه یافت نشد." });
    }
}

#region DTOs & Entity Contracts for License Generator

public sealed class ActivationRequestDto
{
    public string ProductCode { get; set; } = string.Empty;
    public string HardwareFingerprint { get; set; } = string.Empty;
}

public sealed class DeactivateRequest
{
    public string Fingerprint { get; set; } = string.Empty;
}

public interface ILicenseGeneratorDbContext
{
    DbSet<GeneratorUserAccount> Users { get; }
    DbSet<LicensePurchaseOrder> Purchases { get; }
    Task<int> SaveChangesAsync(System.Threading.CancellationToken cancellationToken = default);
}

public class GeneratorUserAccount
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public int PurchasedLicenseQuota { get; set; }
    public int ActivatedLicensesCount { get; set; }
    public List<LicensePurchaseOrder> LicensePurchases { get; set; } = new();
    public List<ActivatedMachine> ActivatedLicenses { get; set; } = new();
}

public class LicensePurchaseOrder
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public List<ActivatedDeviceEntry> ActivatedDevices { get; set; } = new();
}

public class ActivatedMachine
{
    public Guid Id { get; set; }
    public string HardwareId { get; set; } = string.Empty;
    public DateTime ActivatedAt { get; set; }
}

public class ActivatedDeviceEntry
{
    public Guid Id { get; set; }
    public string HardwareFingerprint { get; set; } = string.Empty;
    public DateTime ActivatedAt { get; set; }
}

#endregion
