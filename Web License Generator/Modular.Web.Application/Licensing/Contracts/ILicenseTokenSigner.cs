namespace Modular.Web.Application.Licensing.Contracts;

public interface ILicenseTokenSigner
{
    string SignTokenPayload(object payload);
    bool VerifyToken(string token, out string? payloadJson, out string? errorMessage);
}
