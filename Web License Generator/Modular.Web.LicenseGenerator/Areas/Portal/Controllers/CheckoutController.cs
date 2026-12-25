#nullable enable

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Modular.Web.Core.Enums;
using Modular.Web.Core.Licensing;
using Modular.Web.Infrastructure.Persistence;
using Modular.Web.LicenseGenerator.ViewModels.Portals.Checkouts;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Modular.Web.LicenseGenerator.Areas.Portal.Controllers;

[Area("Portal")]
[Authorize]
public sealed class CheckoutController : Controller
{
    private readonly LicenseGeneratorDbContext _context;

    public CheckoutController(LicenseGeneratorDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    #region 1. پیش‌فاکتور و آغاز سفارش

    [HttpGet]
    public IActionResult Index(string? editionType = "Accounting")
    {
        var model = new CheckoutOrderViewModel
        {
            EditionType = string.IsNullOrWhiteSpace(editionType) ? "Accounting" : editionType.Trim(),
            DurationMonths = 12,
            TargetDomain = HttpContext.Request.Host.Host,
            CustomerName = User.Identity?.Name ?? "کاربر سازمانی"
        };

        model.Amount = CalculatePrice(model.EditionType, model.DurationMonths);
        return View(model);
    }

    [HttpPost]
    [ActionName("ProcessOrder")]
    [ValidateAntiForgeryToken]
    public IActionResult ProcessOrder(CheckoutOrderViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
        {
            return Challenge();
        }

        model.Amount = CalculatePrice(model.EditionType, model.DurationMonths);
        var orderTrackingCode = $"ORD-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}-{RandomNumberGenerator.GetInt32(1000, 9999)}";

        var checkoutSession = new CheckoutSessionData
        {
            TrackingCode = orderTrackingCode,
            CustomerId = userId,
            CustomerName = model.CustomerName,
            EditionType = model.EditionType,
            DurationMonths = model.DurationMonths,
            TargetDomain = model.TargetDomain,
            HardwareId = model.HardwareId,
            Amount = model.Amount,
            SelectedFeatures = GetDefaultFeaturesForEdition(model.EditionType)
        };

        HttpContext.Session.SetString("Current_Checkout_Order", JsonSerializer.Serialize(checkoutSession));

        // هدایت به صفحه جمع‌بندی فاکتور پیش از انتخاب درگاه
        return RedirectToAction(nameof(Invoice), new { trackingCode = orderTrackingCode });
    }

    #endregion

    #region 2. صفحه جمع‌بندی فاکتور و انتخاب درگاه

    [HttpGet]
    public IActionResult Invoice(string trackingCode)
    {
        var sessionData = GetSessionOrder(trackingCode);
        if (sessionData == null)
        {
            TempData["ErrorMessage"] = "فاکتور معتبری یافت نشد یا منقضی شده است.";
            return RedirectToAction(nameof(Index));
        }

        var invoiceVm = new CheckoutInvoiceViewModel
        {
            TrackingCode = sessionData.TrackingCode,
            CustomerName = sessionData.CustomerName,
            EditionType = sessionData.EditionType,
            DurationMonths = sessionData.DurationMonths,
            TargetDomain = sessionData.TargetDomain,
            Amount = sessionData.Amount,
            AvailableGateways = new List<PaymentGatewayOption>
            {
                new() { GatewayKey = "zarinpal", Name = "زرین‌پال (درگاه امن)", Logo = "bi-shield-check", Description = "پرداخت آنلاین با تمامی کارت‌های شتاب" },
                new() { GatewayKey = "mellat", Name = "به پرداخت ملت", Logo = "bi-bank", Description = "مستقیم بانک ملت" },
                new() { GatewayKey = "saman", Name = "پرداخت الکترونیک سامان", Logo = "bi-credit-card-2-front", Description = "سامان کیش" }
            }
        };

        return View(invoiceVm);
    }

    /// <summary>
    /// انتخاب درگاه و انتقال به شبیه‌ساز
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SelectGateway(string trackingCode, string gatewayKey)
    {
        var sessionData = GetSessionOrder(trackingCode);
        if (sessionData == null)
        {
            TempData["ErrorMessage"] = "اطلاعات فاکتور نامعتبر است.";
            return RedirectToAction(nameof(Index));
        }

        // هدایت به شبیه‌ساز درگاه انتخابی
        return RedirectToAction(nameof(SimulatePaymentGateway), new { trackingCode, gateway = gatewayKey });
    }

    #endregion

    #region 3. شبیه‌ساز درگاه پرداخت

    [HttpGet]
    public IActionResult SimulatePaymentGateway(string trackingCode, string gateway = "zarinpal")
    {
        var sessionData = GetSessionOrder(trackingCode);
        if (sessionData == null)
        {
            TempData["ErrorMessage"] = "نشست پرداخت نامعتبر یا منقضی شده است.";
            return RedirectToAction(nameof(Index));
        }

        var gatewayVm = new PaymentGatewayViewModel
        {
            TrackingCode = sessionData.TrackingCode,
            Amount = sessionData.Amount,
            CustomerName = sessionData.CustomerName,
            EditionType = sessionData.EditionType,
            GatewayName = gateway.ToUpperInvariant()
        };

        return View(gatewayVm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PaymentCallback(string trackingCode, bool isSuccessful, CancellationToken cancellationToken)
    {
        var sessionData = GetSessionOrder(trackingCode);
        if (sessionData == null)
        {
            TempData["ErrorMessage"] = "نشست پرداخت منقضی شده است.";
            return RedirectToAction(nameof(Index));
        }

        if (!isSuccessful)
        {
            TempData["ErrorMessage"] = "تراکنش بانکی توسط کاربر لغو گردید.";
            return RedirectToAction(nameof(Index));
        }

        // ۱. اطمینان از وجود مشتری در جدول dbo.Customers برای رفع خطای Foreign Key
        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == sessionData.CustomerId, cancellationToken);

        if (customer == null)
        {
            // در صورتی که مشتری وجود نداشت، رکورد آن با شناسه کاربر لاگین شده ایجاد می‌شود
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty;
            var userPhone = User.FindFirst(ClaimTypes.MobilePhone)?.Value ?? User.FindFirst("phone_number")?.Value;

            customer = new CustomerEntity(
                id: sessionData.CustomerId,
                name: string.IsNullOrWhiteSpace(sessionData.CustomerName) ? (User.Identity?.Name ?? "کاربر سیستم") : sessionData.CustomerName,
                nationalId: null,
                email: userEmail,
                phoneNumber: userPhone,
                companyName: sessionData.CustomerName
            );

            _context.Customers.Add(customer);
            // ابتدا مشتری را ذخیره می‌کنیم تا شناسه در دیتابیس قطعی شود
            await _context.SaveChangesAsync(cancellationToken);
        }

        var licenseId = Guid.NewGuid();
        var issuedDate = DateTimeOffset.UtcNow;
        var expiryDate = issuedDate.AddMonths(sessionData.DurationMonths);
        var licenseNumber = $"LIC-{sessionData.EditionType.ToUpperInvariant()}-{DateTime.UtcNow:yyyyMMdd}-{RandomNumberGenerator.GetInt32(100000, 999999)}";

        var payloadObj = new
        {
            LicenseId = licenseId,
            CustomerId = sessionData.CustomerId,
            CustomerName = sessionData.CustomerName,
            EditionType = sessionData.EditionType,
            TargetDomain = sessionData.TargetDomain,
            HardwareId = sessionData.HardwareId,
            IssuedDate = issuedDate,
            ExpiryDate = expiryDate,
            Features = sessionData.SelectedFeatures
        };

        var rawPayloadJson = JsonSerializer.Serialize(payloadObj);
        var tokenRawBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(rawPayloadJson));
        var signature = GenerateSignature(tokenRawBase64);

        // ۲. تبدیل مجموعه ویژگی‌ها به List<string> جهت سازگاری با EF Core
        var featureList = sessionData.SelectedFeatures != null
            ? new List<string>(sessionData.SelectedFeatures)
            : new List<string>();

        var licenseEntity = new LicenseEntity(
            id: licenseId,
            customerId: customer.Id, // انتساب به Id تایید شده مشتری
            licenseNumber: licenseNumber,
            licenseTokenRaw: tokenRawBase64,
            editionType: sessionData.EditionType,
            status: LicenseStatus.Active.ToString(),
            issuedDate: issuedDate,
            expiryDate: expiryDate,
            targetDomain: sessionData.TargetDomain,
            hardwareId: sessionData.HardwareId,
            customerName: sessionData.CustomerName,
            signature: signature,
            features: featureList
        );

        _context.Licenses.Add(licenseEntity);
        await _context.SaveChangesAsync(cancellationToken);

        HttpContext.Session.Remove("Current_Checkout_Order");

        return RedirectToAction(nameof(Success), new { licenseId = licenseEntity.Id });
    }

    #endregion

    #region 4. صدور موفق و دانلود

    [HttpGet]
    public async Task<IActionResult> Success(Guid licenseId, CancellationToken cancellationToken)
    {
        var license = await _context.Licenses
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == licenseId, cancellationToken);

        if (license == null)
        {
            TempData["ErrorMessage"] = "لایسنس مورد نظر یافت نشد.";
            return RedirectToAction("Index", "MyLicenses");
        }

        var model = new CheckoutSuccessViewModel
        {
            LicenseId = license.Id,
            LicenseNumber = license.LicenseNumber,
            CustomerName = license.CustomerName,
            EditionType = license.EditionType,
            IssuedDate = license.IssuedDate,
            ExpiryDate = license.ExpiryDate,
            TargetDomain = license.TargetDomain,
            HardwareId = license.HardwareId,
            TokenRaw = license.LicenseTokenRaw,
            Signature = license.Signature ?? string.Empty,
            Features = license.Features ?? new List<string>()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadLicenseFile(Guid licenseId, CancellationToken cancellationToken)
    {
        var license = await _context.Licenses
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == licenseId, cancellationToken);

        if (license == null) return NotFound();

        var licenseExport = new
        {
            LicenseKey = license.LicenseNumber,
            Product = license.EditionType,
            Customer = license.CustomerName,
            Issued = license.IssuedDate,
            Expires = license.ExpiryDate,
            Domain = license.TargetDomain,
            Hardware = license.HardwareId,
            Token = license.LicenseTokenRaw,
            Signature = license.Signature
        };

        var json = JsonSerializer.Serialize(licenseExport, new JsonSerializerOptions { WriteIndented = true });
        return File(Encoding.UTF8.GetBytes(json), "application/octet-stream", $"license_{license.EditionType}_{license.LicenseNumber}.lic");
    }

    #endregion

    #region Helpers

    private CheckoutSessionData? GetSessionOrder(string trackingCode)
    {
        var sessionJson = HttpContext.Session.GetString("Current_Checkout_Order");
        if (string.IsNullOrEmpty(sessionJson)) return null;

        var sessionData = JsonSerializer.Deserialize<CheckoutSessionData>(sessionJson);
        return sessionData?.TrackingCode == trackingCode ? sessionData : null;
    }

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var guid) ? guid : Guid.Empty;
    }

    private static decimal CalculatePrice(string editionType, int months)
    {
        decimal baseRate = editionType.ToLowerInvariant() switch
        {
            "federation" => 850_000m,
            "accounting" => 650_000m,
            "enterprise" => 1_200_000m,
            _ => 500_000m
        };
        decimal total = baseRate * months;
        if (months >= 12) total *= 0.85m;
        return Math.Round(total, 0);
    }

    private static List<string> GetDefaultFeaturesForEdition(string editionType)
    {
        return editionType.ToLowerInvariant() switch
        {
            "federation" => new List<string> { "Athletes_Management", "Tournaments_Engine", "License_Verification" },
            "accounting" => new List<string> { "Invoices_Management", "Ledger_Module", "Banking_Transactions" },
            "enterprise" => new List<string> { "Full_Access", "Multi_Tenant", "Audit_Logs" },
            _ => new List<string> { "Basic_Access" }
        };
    }

    private static string GenerateSignature(string tokenRaw)
    {
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(tokenRaw + "_MODULAR_SECRET_SALT"));
        return Convert.ToBase64String(hash);
    }

    #endregion
}
