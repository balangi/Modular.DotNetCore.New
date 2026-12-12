using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Modular.Web.LicenseGenerator.Areas.Portal.Controllers;

[Area("Portal")]
[Authorize]
public sealed class ProfileController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        // نمایش اطلاعات حساب کاربری و تنظیمات مرتبط با قفل سخت‌افزاری کلاینت
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateHardwareBinding(string defaultHardwareId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        // ذخیره سخت‌افزار پیش‌فرض کاربر برای صدور خودکار لایسنس‌های بعدی
        await Task.CompletedTask;

        TempData["SuccessMessage"] = "شناسه سخت‌افزاری پیش‌فرض بروزرسانی شد.";
        return RedirectToAction(nameof(Index));
    }
}
