#nullable enable
using Modular;
using Modular.Web.Core.Licensing;

namespace Modular.Web.LicenseGenerator.ViewModels;

public sealed class CustomerDetailsViewModel
{
    public CustomerEntity Customer { get; set; } = null!;
    public List<LicenseEntity> Licenses { get; set; } = [];
}
