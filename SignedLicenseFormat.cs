namespace LicenseManagement.Client;

/// <summary>
/// The format of a signed license file. Pick the one the software that reads the file verifies.
/// </summary>
public enum SignedLicenseFormat
{
    /// <summary>An XML document with an enveloped signature (XML-DSig): what LicenseManagement.EndUser reads.</summary>
    Xml = 0,

    /// <summary>A compact JWS signed with RS256 (RSA).</summary>
    Jws = 1,

    /// <summary>A compact JWS signed with ES256 (ECDSA P-256).</summary>
    Es256 = 2,

    /// <summary>A compact JWS signed with EdDSA (Ed25519).</summary>
    EdDsa = 3
}
