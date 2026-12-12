using Modular.Web.Core.Licensing;

namespace Modular.Web.Application.Licensing.Contracts;

public interface ILicenseIssuerService
{
    Task<LicenseEntity> IssueLicenseAfterPaymentAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<bool> RevokeLicenseAsync(Guid licenseId, string reason, CancellationToken cancellationToken = default);
}
