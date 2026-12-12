namespace Modular.Web.Infrastructure.Licensing.Generator;

public sealed class LicenseValidationResult
{
    private LicenseValidationResult(
        bool isValid,
        string? error,
        LicensePayload? payload)
    {
        IsValid = isValid;
        Error = error;
        Payload = payload;
    }

    public bool IsValid { get; }

    public string? Error { get; }

    public LicensePayload? Payload { get; }

    public static LicenseValidationResult Valid(LicensePayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return new LicenseValidationResult(
            isValid: true,
            error: null,
            payload: payload);
    }

    public static LicenseValidationResult Invalid(string error)
    {
        return new LicenseValidationResult(
            isValid: false,
            error: error,
            payload: null);
    }
}
