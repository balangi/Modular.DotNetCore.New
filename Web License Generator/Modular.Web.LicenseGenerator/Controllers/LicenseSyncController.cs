using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modular.Web.Infrastructure.Licensing.Generator;
using Modular.Web.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Modular.Web.Controllers.Api;

[ApiController]
[Route("api/v1/licenses")]
public sealed class LicenseSyncController(
    LicenseGeneratorDbContext dbContext,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost("sync")]
    [AllowAnonymous]
    public async Task<IActionResult> SyncLicense([FromBody] LicenseSyncRequestDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.LicenseNumber) && string.IsNullOrWhiteSpace(request.LicenseId))
        {
            return BadRequest(new { success = false, message = "LicenseNumber or LicenseId is required." });
        }

        // جستجوی لایسنس در دیتابیس مرکزی
        var query = dbContext.Licenses.AsQueryable();
        if (!string.IsNullOrWhiteSpace(request.LicenseId) && Guid.TryParse(request.LicenseId, out var gId))
        {
            query = query.where(l => l.Id == gId);
        }
        else
        {
            query = query.where(l => l.LicenseNumber == request.LicenseNumber);
        }

        var licenseEntity = await query.FirstOrDefaultAsync(cancellationToken);
        if (licenseEntity == null)
        {
            return NotFound(new { success = false, message = "License not found in central registry." });
        }

        // بررسی وضعیت ابطال یا انقضا
        if (licenseEntity.Status == Core.Enums.LicenseStatus.Revoked)
        {
            return Ok(new { success = false, status = "Revoked", message = "This license has been revoked by the administrator." });
        }

        if (licenseEntity.ExpiresAtUtc < DateTimeOffset.UtcNow)
        {
            return Ok(new { success = false, status = "Expired", message = "License validity period has expired." });
        }

        // اعتبارسنجی توکن امضاشده با کلید عمومی/خصوصی سامانه
        var publicKeyPem = configuration["Licensing:PublicKeyPem"] ?? string.Empty;
        var validationResult = EcdsaLicenseTokenService.ValidateToken(
            licenseEntity.LicenseTokenRaw,
            publicKeyPem,
            expectedProductCode: null
        );

        if (!validationResult.IsValid)
        {
            return Ok(new { success = false, status = "InvalidSignature", message = validationResult.Error });
        }

        return Ok(new
        {
            success = true,
            status = "Active",
            licenseNumber = licenseEntity.LicenseNumber,
            expiresAtUtc = licenseEntity.ExpiresAtUtc,
            refreshedToken = licenseEntity.LicenseTokenRaw,
            payload = validationResult.Payload
        });
    }
}

public sealed record LicenseSyncRequestDto(string? LicenseId, string? LicenseNumber, string? HardwareId);
