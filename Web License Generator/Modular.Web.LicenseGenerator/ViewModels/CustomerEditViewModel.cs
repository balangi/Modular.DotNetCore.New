#nullable enable
using Modular;

namespace Modular.Web.LicenseGenerator.ViewModels;

public sealed class CustomerEditViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NationalId { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? CompanyName { get; set; }
}
