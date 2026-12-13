namespace Modular.Web.Infrastructure.Licensing;

public class ActivatedDeviceEntry
{
    public Guid Id { get; set; }
    public string HardwareFingerprint { get; set; } = string.Empty;
    public DateTime ActivatedAt { get; set; }
}
