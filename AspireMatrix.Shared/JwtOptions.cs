namespace AspireMatrix.Shared;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "AspireMatrix";

    public string Audience { get; set; } = "AspireMatrixClients";

    public string PublicKey { get; set; } = string.Empty;

    public string PrivateKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 60;
}
