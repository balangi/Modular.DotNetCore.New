namespace Modular.Web.LicenseGenerator.ViewModels;

public sealed class AdminDashboardViewModel
{
    public int TotalLicenses { get; set; }
    public int ActiveLicenses { get; set; }
    public int ExpiredLicenses { get; set; }
    public int TotalModules { get; set; }
    public List<Core.Licensing.LicenseEntity> RecentLicenses { get; set; } = [];
}
