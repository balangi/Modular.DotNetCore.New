using Modular.Web.Application.Licensing.Contracts;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Modular.Web.Infrastructure.Licensing;

public sealed class EcdsaLicenseTokenSigner : ILicenseTokenSigner
{
    private readonly ECDsa _ecdsa;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public EcdsaLicenseTokenSigner(string privateKeyPemOrBase64, string? publicKeySpkiBase64 = null)
    {
        _ecdsa = ECDsa.Create();

        if (privateKeyPemOrBase64.Contains("BEGIN PRIVATE KEY"))
        {
            _ecdsa.ImportFromPem(privateKeyPemOrBase64);
        }
        else
        {
            var privateKeyBytes = Convert.FromBase64String(privateKeyPemOrBase64);
            _ecdsa.ImportPkcs8PrivateKey(privateKeyBytes, out _);
        }
    }

    public string SignTokenPayload(object payload)
    {
        var jsonPayload = JsonSerializer.Serialize(payload, JsonOptions);
        var payloadBytes = Encoding.UTF8.GetBytes(jsonPayload);

        var signatureBytes = _ecdsa.SignData(payloadBytes, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

        var encodedPayload = Base64UrlEncode(payloadBytes);
        var encodedSignature = Base64UrlEncode(signatureBytes);

        return $"{encodedPayload}.{encodedSignature}";
    }

    public bool VerifyToken(string token, out string? payloadJson, out string? errorMessage)
    {
        payloadJson = null;
        errorMessage = null;

        var parts = token.Split('.');
        if (parts.Length != 2)
        {
            errorMessage = "Invalid token structure format.";
            return false;
        }

        try
        {
            var payloadBytes = Base64UrlDecode(parts[0]);
            var signatureBytes = Base64UrlDecode(parts[1]);

            if (!_ecdsa.VerifyData(payloadBytes, signatureBytes, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
            {
                errorMessage = "Cryptographic signature verification failed.";
                return false;
            }

            payloadJson = Encoding.UTF8.GetString(payloadBytes);
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = $"Exception during token verification: {ex.Message}";
            return false;
        }
    }

    private static string Base64UrlEncode(byte[] input) =>
        Convert.ToBase64String(input).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string input)
    {
        var working = input.Replace('-', '+').Replace('_', '/');
        switch (working.Length % 4)
        {
            case 2: working += "=="; break;
            case 3: working += "="; break;
        }
        return Convert.FromBase64String(working);
    }
}
