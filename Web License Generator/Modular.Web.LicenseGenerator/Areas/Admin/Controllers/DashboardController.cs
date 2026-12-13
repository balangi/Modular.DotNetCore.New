using global::Modular.Web.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Modular.Web.Core.Enums;
using Modular.Web.LicenseGenerator.ViewModels;

namespace Modular.Web.LicenseGenerator.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Administrator")]
public sealed class DashboardController(LicenseGeneratorDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var totalLicenses = await dbContext.Licenses
            .CountAsync(cancellationToken);

        var activeLicenses = await dbContext.Licenses
            .CountAsync(l => l.Status == LicenseStatus.Active, cancellationToken);

        var now = DateTimeOffset.UtcNow;

        var expiredLicenses = await dbContext.Licenses
            .CountAsync(
                l => l.Status == LicenseStatus.Expired || l.ExpiryDate < now,
                cancellationToken);

        var totalModules = await dbContext.Modules
            .CountAsync(cancellationToken);

        var recentLicenses = await dbContext.Licenses
            .OrderByDescending(l => l.IssuedDate)
            .Take(5)
            .ToListAsync(cancellationToken);

        var viewModel = new AdminDashboardViewModel
        {
            TotalLicenses = totalLicenses,
            ActiveLicenses = activeLicenses,
            ExpiredLicenses = expiredLicenses,
            TotalModules = totalModules,
            RecentLicenses = recentLicenses
        };

        return View(viewModel);
    }
}
