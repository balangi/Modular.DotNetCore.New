using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Modular.Web.Application.Abstractions;
using Modular.Web.Infrastructure.Licensing.Generator;
using Modular.Web.LicenseGenerator.Models;
using System.Diagnostics;

namespace Modular.Web.LicenseGenerator.Controllers;

public class HomeController : Controller
{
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
        var userId = _currentUserContext.GetUserId();

        // ۱. بررسی تعداد لایسنس‌های خریداری شده و استفاده نشده کاربر در دیتابیس سایت
        var userAccount = await _dbContext.Users.Include(u => u.LicensePurchases).FirstOrDefaultAsync(u => u.Id == userId);

        int totalAllowed = userAccount.PurchasedLicenseQuota; // مثلا 3 عدد
        int usedCount = userAccount.ActivatedLicensesCount;     // مثلا 1 عدد

        if (usedCount >= totalAllowed)
        {
            return BadRequest(new { success = false, message = "سهمیه لایسنس شما به پایان رسیده است. لطفاً لایسنس جدید خریداری کنید." });
        }

        // ۲. دیکد یا اعتبارسنجی مشخصات سخت‌افزاری ارسالی از سمت مشتری
        var clientHardwareId = request.HardwareFingerprint;
        if (string.IsNullOrEmpty(clientHardwareId))
        {
            return BadRequest(new { success = false, message = "شناسه سخت‌افزاری نامعتبر است." });
        }

        // ۳. ساخت پیلود لایسنس قفل‌شده روی این سخت‌افزار خاص
        var payload = new LicensePayload
        {
            LicenseId = Guid.NewGuid(),
            ProductCode = request.ProductCode, // مثلا MODULAR_FEDERATION_TT
            CustomerName = userAccount.FullName,
            NationalId = userAccount.NationalId,
            HardwareId = clientHardwareId, // قفل روی این سخت‌افزار
            IssuedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddYears(1),
            AllowedModuleTypes = new[] { "General", "FederationSpecific" },
            AllowedModules = new[] { "IdentityManagement", "ModuleManagement", "FederationManagement" }
        };

        // ۴. امضا با کلید خصوصی سرور مرکزی
        string privateKeyPem = System.IO.File.ReadAllText("license-private-key.pem");
        string signedToken = EcdsaLicenseTokenService.CreateToken(payload, privateKeyPem);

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
    public async Task<IActionResult> Deactivate([FromBody] DeactivateRequest request)
    {
        var purchase = await _db.Purchases.Include(p => p.ActivatedDevices)
                                .FirstOrDefaultAsync(p => p.UserId == User.Identity.Name);

        var device = purchase?.ActivatedDevices.FirstOrDefault(d => d.HardwareFingerprint == request.Fingerprint);

        if (device != null)
        {
            purchase.ActivatedDevices.Remove(device);
            await _db.SaveChangesAsync();
            return Ok(new { message = "سهمیه لایسنس با موفقیت آزاد شد." });
        }
        return NotFound("دستگاه یافت نشد.");
    }
}
