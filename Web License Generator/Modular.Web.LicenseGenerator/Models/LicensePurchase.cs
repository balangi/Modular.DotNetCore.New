namespace Modular.Web.LicenseGenerator.Models;

public class LicensePurchase
{
    public Guid Id { get; set; }
    public string UserId { get; set; }
    public string ProductCode { get; set; } // مثل MODULAR_FEDERATION_TT
    public int Quota { get; set; } // تعداد مجاز نصب
    public List<ActivatedDevice> ActivatedDevices { get; set; } = new();
}

public class ActivatedDevice
{
    public string HardwareFingerprint { get; set; }
    public DateTime ActivatedAt { get; set; }
}
