#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Modular.Web.Infrastructure.Persistence;
using Modular.Web.LicenseGenerator.ViewModels;

namespace Modular.Web.LicenseGenerator.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public sealed class AuditController : Controller
{
    private readonly LicenseGeneratorDbContext _dbContext;
    private readonly ILogger<AuditController> _logger;

    public AuditController(
        LicenseGeneratorDbContext dbContext,
        ILogger<AuditController> logger)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// لیست لاگ‌های اعتبارسنجی و ممیزی سیستم همراه با امکان فیلتر
    /// GET: /Admin/Audit
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] LicenseAuditFilterViewModel filter, CancellationToken cancellationToken)
    {
        try
        {
            // ۱. شروع کوئری از جدول ممیزی / لاگ اعتبارسنجی
            // در صورتی که در دیتابیس جدول اختصاصی AuditLogs/ValidationLogs دارید از آن استفاده می‌شود؛
            // در غیر این صورت به عنوان فال‌بک با جدول Licenses کوئری گرفته می‌شود.
            var query = _dbContext.LicenseValidationLogs
                .AsNoTracking()
                .AsQueryable();

            // فیلتر بر اساس شماره لایسنس
            if (!string.IsNullOrWhiteSpace(filter.LicenseNumber))
            {
                var term = filter.LicenseNumber.Trim();
                query = query.Where(x => x.LicenseNumber.Contains(term));
            }

            // فیلتر بر اساس کد سخت‌افزار (Machine Fingerprint / HardwareId)
            if (!string.IsNullOrWhiteSpace(filter.HardwareId))
            {
                var hw = filter.HardwareId.Trim();
                query = query.Where(x => x.HardwareId != null && x.HardwareId.Contains(hw));
            }

            // فیلتر بر اساس دامنه یا آدرس سرور
            if (!string.IsNullOrWhiteSpace(filter.TargetDomain))
            {
                var domain = filter.TargetDomain.Trim();
                query = query.Where(x => x.TargetDomain != null && x.TargetDomain.Contains(domain));
            }

            // فیلتر بر اساس موفق/ناموفق بودن عملیات
            if (filter.IsSuccess.HasValue)
            {
                query = query.Where(x => x.IsSuccess == filter.IsSuccess.Value);
            }

            // فیلتر بر اساس نوع رخداد (مثل تخلف امضا، تاریخ انقضا و ...)
            if (!string.IsNullOrWhiteSpace(filter.EventType))
            {
                query = query.Where(x => x.EventType == filter.EventType);
            }

            // فیلتر بازه زمانی
            if (filter.FromDateUtc.HasValue)
            {
                query = query.Where(x => x.TimestampUtc >= filter.FromDateUtc.Value);
            }
            if (filter.ToDateUtc.HasValue)
            {
                query = query.Where(x => x.TimestampUtc <= filter.ToDateUtc.Value);
            }

            // مرتب‌سازی بر اساس جدیدترین رخدادها و بارگذاری ۵۰ ردیف اخیر
            var auditRecords = await query
                .OrderByDescending(x => x.TimestampUtc)
                .Take(100)
                .Select(x => new LicenseAuditItemViewModel
                {
                    Id = x.Id,
                    LicenseId = x.LicenseId,
                    LicenseNumber = x.LicenseNumber,
                    CustomerName = x.CustomerName,
                    EventType = x.EventType,
                    IsSuccess = x.IsSuccess,
                    FailureReason = x.FailureReason,
                    HardwareId = x.HardwareId,
                    TargetDomain = x.TargetDomain,
                    ClientIp = x.ClientIp,
                    TimestampUtc = x.TimestampUtc
                })
                .ToListAsync(cancellationToken);

            filter.Items = auditRecords;
            return View(filter);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "خطا در بازیابی گزارشات لاگ ممیزی و اعتبارسنجی لایسنس.");
            TempData["ErrorMessage"] = "خطا در بارگذاری لاگ‌ها: " + ex.Message;
            return View(filter);
        }
    }

    /// <summary>
    /// مشاهده جزئیات یک رکورد لاگ یا تخلف خاص
    /// GET: /Admin/Audit/Details/{id}
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var log = await _dbContext.LicenseValidationLogs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (log == null)
        {
            return NotFound("رکورد ممیزی مورد نظر یافت نشد.");
        }

        return View(log);
    }

    /// <summary>
    /// صفحه گزارش سریع تخلفات اعتبارسنجی (جعلی بودن امضا، دستکاری توکن، عدم تطابق سخت‌افزار)
    /// GET: /Admin/Audit/Violations
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Violations(CancellationToken cancellationToken)
    {
        var violations = await _dbContext.LicenseValidationLogs
            .AsNoTracking()
            .Where(x => !x.IsSuccess)
            .OrderByDescending(x => x.TimestampUtc)
            .Take(100)
            .Select(x => new LicenseAuditItemViewModel
            {
                Id = x.Id,
                LicenseId = x.LicenseId,
                LicenseNumber = x.LicenseNumber,
                CustomerName = x.CustomerName,
                EventType = x.EventType,
                IsSuccess = false,
                FailureReason = x.FailureReason,
                HardwareId = x.HardwareId,
                TargetDomain = x.TargetDomain,
                ClientIp = x.ClientIp,
                TimestampUtc = x.TimestampUtc
            })
            .ToListAsync(cancellationToken);

        return View(violations);
    }
}
