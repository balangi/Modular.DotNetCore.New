using Microsoft.EntityFrameworkCore;
using Modular.Web.Application.Quota.Contracts;
using Modular.Web.Infrastructure.Persistence;

namespace Modular.Web.Infrastructure.Quotas;

public sealed class QuotaValidatorService(LicenseGeneratorDbContext dbContext) : IQuotaValidatorService
{
    public async Task<bool> CheckAndIncrementQuotaAsync(Guid licenseId, string metricKey, int incrementBy = 1, CancellationToken cancellationToken = default)
    {
        var tracking = await dbContext.QuotaTrackings
            .FirstOrDefaultAsync(q => q.LicenseId == licenseId && q.MetricKey == metricKey, cancellationToken);

        if (tracking == null)
        {
            return true; // اگر سهمیه‌ای تعریف نشده باشد، محدودیت اعمال نمی‌شود
        }

        if (tracking.CurrentUsage + incrementBy > tracking.MaxAllowed)
        {
            return false; // تجاوز از سهمیه مجاز
        }

        tracking.CurrentUsage += incrementBy;
        tracking.LastUpdatedUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<Dictionary<string, (int Current, int Max)>> GetLicenseUsageSummaryAsync(Guid licenseId, CancellationToken cancellationToken = default)
    {
        var trackings = await dbContext.QuotaTrackings
            .Where(q => q.LicenseId == licenseId)
            .ToListAsync(cancellationToken);

        var summary = new Dictionary<string, (int Current, int Max)>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in trackings)
        {
            summary[t.MetricKey] = (t.CurrentUsage, t.MaxAllowed);
        }

        return summary;
    }
}
