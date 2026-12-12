using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;


namespace Modular.Web.Infrastructure.Licensing.Generator;

public sealed class EcdsaLicenseTokenService
{
    private const string Algorithm = "ES256";
    private const string TokenType = "LIC";
    private const int P256SignatureSize = 64;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    /// <summary>
    /// یک جفت کلید ECDSA تولید می‌کند.
    /// PrivateKeyPem فقط باید نزد تولیدکننده لایسنس نگهداری شود.
    /// PublicKeyPem می‌تواند داخل Modular.Web قرار بگیرد.
    /// </summary>
    public static EcdsaKeyPair GenerateKeyPair()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        var privateKeyPem = ecdsa.ExportPkcs8PrivateKeyPem();
        var publicKeyPem = ecdsa.ExportSubjectPublicKeyInfoPem();

        return new EcdsaKeyPair(
            PrivateKeyPem: privateKeyPem,
            PublicKeyPem: publicKeyPem,
            PublicKeyFingerprint: CalculatePublicKeyFingerprint(ecdsa));
    }

    /// <summary>
    /// یک لایسنس را با کلید خصوصی امضا می‌کند.
    /// </summary>
    public static string CreateToken(
        LicensePayload payload,
        string privateKeyPem)
    {
        ArgumentNullException.ThrowIfNull(payload);

        if (string.IsNullOrWhiteSpace(privateKeyPem))
        {
            throw new ArgumentException(
                "Private key is required.",
                nameof(privateKeyPem));
        }

        ValidatePayloadForCreation(payload);

        var header = new LicenseTokenHeader
        {
            Alg = Algorithm,
            Typ = TokenType
        };

        var headerJson = JsonSerializer.Serialize(header, JsonOptions);
        var payloadJson = JsonSerializer.Serialize(payload, JsonOptions);

        var encodedHeader = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        var encodedPayload = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));

        // در JWS امضا روی متن encodedHeader.encodedPayload انجام می‌شود.
        var signingInput = $"{encodedHeader}.{encodedPayload}";
        var signingBytes = Encoding.ASCII.GetBytes(signingInput);

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportFromPem(privateKeyPem);

        // ES256 به R || S نیاز دارد، نه DER.
        var signature = ecdsa.SignData(
            signingBytes,
            HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

        if (signature.Length != P256SignatureSize)
        {
            throw new CryptographicException(
                $"Invalid ES256 signature length. Expected {P256SignatureSize} bytes, got {signature.Length}.");
        }

        var encodedSignature = Base64UrlEncode(signature);

        return $"{signingInput}.{encodedSignature}";
    }

    /// <summary>
    /// توکن لایسنس را با کلید عمومی اعتبارسنجی می‌کند.
    /// </summary>
    public static LicenseValidationResult ValidateToken(
        string token,
        string publicKeyPem,
        string? expectedProductCode = null,
        DateTimeOffset? nowUtc = null,
        TimeSpan? clockSkew = null)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return LicenseValidationResult.Invalid("License token is empty.");
        }

        if (string.IsNullOrWhiteSpace(publicKeyPem))
        {
            return LicenseValidationResult.Invalid("Public key is empty.");
        }

        var parts = token.Split('.');

        if (parts.Length != 3)
        {
            return LicenseValidationResult.Invalid(
                "License token must contain exactly three sections.");
        }

        try
        {
            var headerBytes = Base64UrlDecode(parts[0]);
            var payloadBytes = Base64UrlDecode(parts[1]);
            var signatureBytes = Base64UrlDecode(parts[2]);

            var header = JsonSerializer.Deserialize<LicenseTokenHeader>(
                headerBytes,
                JsonOptions);

            if (header is null)
            {
                return LicenseValidationResult.Invalid(
                    "License header is invalid.");
            }

            if (!string.Equals(header.Alg, Algorithm, StringComparison.Ordinal))
            {
                return LicenseValidationResult.Invalid(
                    $"Unsupported signing algorithm: {header.Alg}.");
            }

            if (!string.Equals(header.Typ, TokenType, StringComparison.Ordinal))
            {
                return LicenseValidationResult.Invalid(
                    $"Unsupported token type: {header.Typ}.");
            }

            if (signatureBytes.Length != P256SignatureSize)
            {
                return LicenseValidationResult.Invalid(
                    "ES256 signature must contain exactly 64 bytes.");
            }

            var signingInput = $"{parts[0]}.{parts[1]}";
            var signingBytes = Encoding.ASCII.GetBytes(signingInput);

            using var ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(publicKeyPem);

            var signatureIsValid = ecdsa.VerifyData(
                signingBytes,
                signatureBytes,
                HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

            if (!signatureIsValid)
            {
                return LicenseValidationResult.Invalid(
                    "License signature is invalid.");
            }

            var payload = JsonSerializer.Deserialize<LicensePayload>(
                payloadBytes,
                JsonOptions);

            if (payload is null)
            {
                return LicenseValidationResult.Invalid(
                    "License payload is invalid.");
            }

            var payloadValidation = ValidatePayload(
                payload,
                expectedProductCode,
                nowUtc ?? DateTimeOffset.UtcNow,
                clockSkew ?? TimeSpan.FromMinutes(2));

            if (!payloadValidation.IsValid)
            {
                return payloadValidation;
            }

            return LicenseValidationResult.Valid(payload);
        }
        catch (FormatException ex)
        {
            return LicenseValidationResult.Invalid(
                $"License contains invalid Base64Url data: {ex.Message}");
        }
        catch (JsonException ex)
        {
            return LicenseValidationResult.Invalid(
                $"License JSON is invalid: {ex.Message}");
        }
        catch (CryptographicException ex)
        {
            return LicenseValidationResult.Invalid(
                $"License cryptographic validation failed: {ex.Message}");
        }
    }

    /// <summary>
    /// اثر انگشت کلید عمومی را با SHA-256 محاسبه می‌کند.
    /// </summary>
    public static string CalculatePublicKeyFingerprint(string publicKeyPem)
    {
        if (string.IsNullOrWhiteSpace(publicKeyPem))
        {
            throw new ArgumentException(
                "Public key is required.",
                nameof(publicKeyPem));
        }

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportFromPem(publicKeyPem);

        return CalculatePublicKeyFingerprint(ecdsa);
    }

    private static string CalculatePublicKeyFingerprint(ECDsa ecdsa)
    {
        var publicKeyDer = ecdsa.ExportSubjectPublicKeyInfo();
        var hash = SHA256.HashData(publicKeyDer);

        return $"sha256-{Convert.ToHexString(hash).ToLowerInvariant()}";
    }

    private static void ValidatePayloadForCreation(LicensePayload payload)
    {
        if (payload.LicenseId == Guid.Empty)
        {
            throw new ArgumentException(
                "LicenseId cannot be empty.",
                nameof(payload));
        }

        if (string.IsNullOrWhiteSpace(payload.ProductCode))
        {
            throw new ArgumentException(
                "ProductCode is required.",
                nameof(payload));
        }

        if (string.IsNullOrWhiteSpace(payload.CustomerName))
        {
            throw new ArgumentException(
                "CustomerName is required.",
                nameof(payload));
        }

        if (payload.IssuedAtUtc > payload.ExpiresAtUtc)
        {
            throw new ArgumentException(
                "IssuedAtUtc cannot be later than ExpiresAtUtc.",
                nameof(payload));
        }

        if (payload.ExpiresAtUtc <= DateTimeOffset.UtcNow)
        {
            throw new ArgumentException(
                "License expiration must be in the future.",
                nameof(payload));
        }
    }

    private static LicenseValidationResult ValidatePayload(
        LicensePayload payload,
        string? expectedProductCode,
        DateTimeOffset nowUtc,
        TimeSpan clockSkew)
    {
        if (payload.LicenseId == Guid.Empty)
        {
            return LicenseValidationResult.Invalid(
                "LicenseId is empty.");
        }

        if (string.IsNullOrWhiteSpace(payload.ProductCode))
        {
            return LicenseValidationResult.Invalid(
                "ProductCode is empty.");
        }

        if (payload.IssuedAtUtc > payload.ExpiresAtUtc)
        {
            return LicenseValidationResult.Invalid(
                "License issue date is later than expiration date.");
        }

        if (expectedProductCode is not null &&
            !string.Equals(
                payload.ProductCode,
                expectedProductCode,
                StringComparison.OrdinalIgnoreCase))
        {
            return LicenseValidationResult.Invalid(
                $"Product code '{payload.ProductCode}' is not valid for this application.");
        }

        if (payload.IssuedAtUtc > nowUtc.Add(clockSkew))
        {
            return LicenseValidationResult.Invalid(
                "License has not become valid yet.");
        }

        if (payload.ExpiresAtUtc < nowUtc.Subtract(clockSkew))
        {
            return LicenseValidationResult.Invalid(
                "License has expired.");
        }

        return LicenseValidationResult.Valid(payload);
    }

    private static string Base64UrlEncode(byte[] data)
    {
        return Convert
            .ToBase64String(data)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static byte[] Base64UrlDecode(string value)
    {
        var base64 = value
            .Replace('-', '+')
            .Replace('_', '/');

        base64 += (base64.Length % 4) switch
        {
            0 => string.Empty,
            2 => "==",
            3 => "=",
            _ => throw new FormatException("Invalid Base64Url length.")
        };

        return Convert.FromBase64String(base64);
    }
}
