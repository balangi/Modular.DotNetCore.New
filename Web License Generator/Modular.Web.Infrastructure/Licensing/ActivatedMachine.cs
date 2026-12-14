namespace Modular.Web.Infrastructure.Licensing;

public class ActivatedMachine
{
    public Guid Id { get; set; }
    public string HardwareId { get; set; } = string.Empty;
    public DateTime ActivatedAt { get; set; }
}
