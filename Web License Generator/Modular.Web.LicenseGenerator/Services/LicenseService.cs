
using Modular.Web.Infrastructure.Runtime.Licensing;
using System.Security.Cryptography;
using System.Text.Json;

namespace Modular.Web.LicenseGenerator.Services;

public sealed class LicenseService
{
    private readonly string _privateKeyBase64;
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    // کلید خصوصی از appsettings یا ورودی سازنده داده می‌شود؛ هرگز در کد هاردکد نشود.
    public LicenseService(string privateKeyBase64)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(privateKeyBase64);
        _privateKeyBase64 = privateKeyBase64;
    }

    public string GenerateLicenseToken(LicensePayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        // همان تنظیمات JSON که در LicenseSignatureValidator استفاده شده (Web defaults => camelCase)
        var payloadBytes = JsonSerializer.SerializeToUtf8Bytes(payload, _json);

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportPkcs8PrivateKey(Convert.FromBase64String(_privateKeyBase64), out _);

        var signature = ecdsa.SignData(payloadBytes, HashAlgorithmName.SHA256);
        return $"{ToBase64Url(payloadBytes)}.{ToBase64Url(signature)}";
    }

    private static string ToBase64Url(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

