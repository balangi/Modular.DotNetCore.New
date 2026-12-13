using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modular.Web.Application.Abstractions;
using System.Security.Claims;

namespace Modular.Web.LicenseGenerator.Areas.Portal.Controllers;

[Area("Portal")]
[Authorize] // دسترسی فقط برای کاربران لاگین‌کرده
public sealed class MyLicensesController(ILicenseRepository licenseRepository) : Controller
{
    private readonly ILicenseRepository _licenseRepository = licenseRepository;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();

        // دریافت لایسنس‌های متعلق به کاربر جاری
        var licenses = await _licenseRepository.GetByUserIdAsync(userId);
        return View(licenses);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadLicFile(Guid id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var license = await _licenseRepository.GetByIdAsync(id);

        if (license is null || license.UserId != userId)
            return NotFound();

        // تولید فایل .lic با فرمت متنی (متن توکن خام یا JSON)
        var tokenBytes = System.Text.Encoding.UTF8.GetBytes(license.TokenRaw);
        return File(tokenBytes, "application/octet-stream", $"license-{license.LicenseNumber}.lic");
    }
}
