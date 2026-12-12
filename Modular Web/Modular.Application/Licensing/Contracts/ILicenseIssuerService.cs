using Modular.Core.Licensing;

namespace Modular.Application.Licensing.Contracts;

public interface ILicenseIssuerService
{
    Task<License> IssueLicenseAfterPaymentAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<bool> RevokeLicenseAsync(Guid licenseId, string reason, CancellationToken cancellationToken = default);
}
