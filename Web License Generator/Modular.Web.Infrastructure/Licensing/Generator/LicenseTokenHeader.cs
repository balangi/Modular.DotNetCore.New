using System.Text.Json.Serialization;


namespace Modular.Web.Infrastructure.Licensing.Generator;

public sealed class LicenseTokenHeader
{
    [JsonPropertyName("alg")]
    public string Alg { get; init; } = string.Empty;

    [JsonPropertyName("typ")]
    public string Typ { get; init; } = string.Empty;
}
