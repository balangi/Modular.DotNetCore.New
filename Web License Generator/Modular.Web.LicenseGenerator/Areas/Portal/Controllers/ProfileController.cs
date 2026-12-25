#nullable enable
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Modular.Web.Core.Licensing;
using Modular.Web.Infrastructure.Persistence;
using Modular.Web.LicenseGenerator.ViewModels.Portals.Profiles;
using System.Security.Claims;

namespace Modular.Web.LicenseGenerator.Areas.Portal.Controllers;

[Area("Portal")]
[Authorize]
public sealed class ProfileController : Controller
{
    private readonly LicenseGeneratorDbContext _context;

    public ProfileController(LicenseGeneratorDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    private Guid GetCurrentUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var guid) ? guid : Guid.Empty;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
        {
            return Challenge();
        }

        var customer = await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == userId, cancellationToken);

        if (customer == null)
        {
            // اگر هنوز رکورد مشتری ثبت نشده بود، یک مدل پیش‌فرض بر اساس اطلاعات اتریبیوت‌ها می‌سازیم
            var model = new ProfileViewModel
            {
                Id = userId,
                FullName = User.Identity?.Name ?? string.Empty,
                Email = User.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty,
                PhoneNumber = User.FindFirst(ClaimTypes.MobilePhone)?.Value ?? User.FindFirst("phone_number")?.Value,
                TargetDomain = HttpContext.Request.Host.Host
            };
            return View(model);
        }

        var profileVm = new ProfileViewModel
        {
            Id = customer.Id,
            FullName = customer.FullName,
            NationalId = customer.NationalId,
            Email = customer.Email,
            PhoneNumber = customer.PhoneNumber,
            CompanyName = customer.CompanyName,
            // در صورت وجود فیلدهای HardwareId یا TargetDomain سفارشی در CustomerEntity می‌توانید لود کنید
            TargetDomain = HttpContext.Request.Host.Host
        };

        return View(profileVm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(ProfileViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userId = GetCurrentUserId();
        if (userId == Guid.Empty)
        {
            return Challenge();
        }

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == userId, cancellationToken);

        if (customer == null)
        {
            // ایجاد رکورد جدید مشتری در صورت عدم وجود
            customer = new CustomerEntity(
                id: userId,
                name: model.FullName,
                nationalId: model.NationalId,
                email: model.Email,
                phoneNumber: model.PhoneNumber,
                companyName: model.CompanyName
            );
            _context.Customers.Add(customer);
        }
        else
        {
            // بروزرسانی اطلاعات موجود
            customer.Update(
                name: model.FullName,
                nationalId: model.NationalId,
                email: model.Email,
                phoneNumber: model.PhoneNumber,
                companyName: model.CompanyName
            );
        }

        await _context.SaveChangesAsync(cancellationToken);

        TempData["SuccessMessage"] = "اطلاعات پروفایل و تنظیمات سخت‌افزاری با موفقیت ذخیره شد.";
        return RedirectToAction(nameof(Index));
    }
}
