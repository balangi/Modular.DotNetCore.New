namespace Modular.Web.Infrastructure.Licensing.Generator;

public sealed record EcdsaKeyPair(
    string PrivateKeyPem,
    string PublicKeyPem,
    string PublicKeyFingerprint);
