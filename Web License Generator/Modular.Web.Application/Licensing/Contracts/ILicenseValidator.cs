#nullable enable
using Modular.Web.Application.Abstractions;

namespace Modular.Web.Application.Licensing.Contracts;

/// <summary>Host/infrastructure implementation should perform cryptographic signature verification.</summary>
public interface ILicenseValidator
{
    Task<LicenseValidation> ValidateAsync(LicenseRecord license, DateTimeOffset now, CancellationToken cancellationToken = default);
}
