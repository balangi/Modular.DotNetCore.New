using System.Text.Json.Serialization;


namespace Modular.Web.Infrastructure.Licensing.Generator;

public sealed class LicensePayload
{
    [JsonPropertyName("licenseId")]
    public Guid LicenseId { get; init; }

    [JsonPropertyName("productCode")]
    public string ProductCode { get; init; } = string.Empty;

    [JsonPropertyName("customerName")]
    public string CustomerName { get; init; } = string.Empty;

    [JsonPropertyName("nationalId")]
    public string? NationalId { get; init; }

    [JsonPropertyName("licenseType")]
    public string LicenseType { get; init; } = string.Empty;

    [JsonPropertyName("issuedAtUtc")]
    public DateTimeOffset IssuedAtUtc { get; init; }

    [JsonPropertyName("expiresAtUtc")]
    public DateTimeOffset ExpiresAtUtc { get; init; }

    [JsonPropertyName("allowedModuleTypes")]
    public IReadOnlyList<string> AllowedModuleTypes { get; init; } =
        Array.Empty<string>();

    [JsonPropertyName("allowedModules")]
    public IReadOnlyList<string> AllowedModules { get; init; } =
        Array.Empty<string>();

    [JsonPropertyName("features")]
    public IReadOnlyList<string> Features { get; init; } =
        Array.Empty<string>();

    [JsonPropertyName("publicKeyFingerprint")]
    public string? PublicKeyFingerprint { get; init; }
}
