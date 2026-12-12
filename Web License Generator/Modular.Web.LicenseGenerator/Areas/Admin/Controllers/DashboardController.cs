using global::Modular.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Modular.Web.LicenseGenerator.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Administrator")]
public sealed class DashboardController(LicenseGeneratorDbContext dbContext) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var totalLicenses = await dbContext.Licenses.CountAsync(cancellationToken);
        var activeLicenses = await dbContext.Licenses.CountAsync(l => l.Status == Core.Enums.LicenseStatus.Active, cancellationToken);
        var expiredLicenses = await dbContext.Licenses.CountAsync(l => l.Status == Core.Enums.LicenseStatus.Expired || (l.ExpiryDate.HasValue && l.ExpiryDate.Value < DateTimeOffset.UtcNow), cancellationToken);

        var totalModules = await dbContext.Modules.CountAsync(cancellationToken);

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

public sealed class AdminDashboardViewModel
{
    public int TotalLicenses { get; set; }
    public int ActiveLicenses { get; set; }
    public int ExpiredLicenses { get; set; }
    public int TotalModules { get; set; }
    public List<Core.Licensing.LicenseEntity> RecentLicenses { get; set; } = [];
}
