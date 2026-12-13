namespace Modular.Web.Infrastructure.Licensing;

public class LicensePurchaseOrder
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public List<ActivatedDeviceEntry> ActivatedDevices { get; set; } = new();
}
