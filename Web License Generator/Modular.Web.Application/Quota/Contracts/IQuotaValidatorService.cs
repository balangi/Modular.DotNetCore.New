namespace Modular.Web.Application.Quota.Contracts;

public interface IQuotaValidatorService
{
    Task<bool> CheckAndIncrementQuotaAsync(Guid licenseId, string metricKey, int incrementBy = 1, CancellationToken cancellationToken = default);
    Task<Dictionary<string, (int Current, int Max)>> GetLicenseUsageSummaryAsync(Guid licenseId, CancellationToken cancellationToken = default);
}