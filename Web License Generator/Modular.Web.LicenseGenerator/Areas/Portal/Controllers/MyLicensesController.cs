#nullable enable

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modular.Web.Application.Abstractions;
using System.Security.Claims;
using System.Text;

namespace Modular.Web.LicenseGenerator.Areas.Portal.Controllers;

[Area("Portal")]
[Authorize] // دسترسی فقط برای کاربران لاگین‌کرده
public sealed class MyLicensesController : Controller
{
    private readonly ILicenseRepository _licenseRepository;

    public MyLicensesController(ILicenseRepository licenseRepository)
    {
        _licenseRepository = licenseRepository ?? throw new ArgumentNullException(nameof(licenseRepository));
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        // دریافت لایسنس‌های متعلق به کاربر جاری
        //var licenses = await _licenseRepository.GetByUserIdAsync(Guid.TryParse( userId), cancellationToken);
        var licenses = await _licenseRepository.GetByUserIdAsync(Guid.NewGuid(), cancellationToken);

        return View(licenses);
    }

    [HttpGet]
    public async Task<IActionResult> DownloadLicFile(Guid id, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var license = await _licenseRepository.GetByIdAsync(id, cancellationToken);

        if (license is null || license.UserId.ToString() != userId)
        {
            return NotFound();
        }

        // تولید فایل .lic با فرمت متنی (متن توکن خام یا امضاشده)
        var tokenContent = !string.IsNullOrWhiteSpace(license.TokenRaw) ? license.TokenRaw : license.Signature ?? string.Empty;
        var tokenBytes = Encoding.UTF8.GetBytes(tokenContent);

        return File(tokenBytes, "application/octet-stream", $"license-{license.LicenseNumber}.lic");
    }
}
