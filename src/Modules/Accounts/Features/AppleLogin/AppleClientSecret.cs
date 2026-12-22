using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Joelitaire.Modules.Accounts;

internal static class AppleClientSecret
{
    internal static string Create(AppleLoginSettings settings)
    {
        using var key = ECDsa.Create();
        key.ImportFromPem(settings.PrivateKey!.Replace("\\n", "\n"));
        if (key.KeySize != 256) throw new InvalidOperationException("Apple requires a P-256 private key.");
        var signingKey = new ECDsaSecurityKey(key) { KeyId = settings.KeyId, CryptoProviderFactory = new() { CacheSignatureProviders = false } };
        var now = DateTime.UtcNow;
        var jwt = new JwtSecurityToken(settings.TeamId, AppleLoginSettings.Issuer,
            [new("sub", settings.ClientId!),
                new(JwtRegisteredClaimNames.Iat, EpochTime.GetIntDate(now).ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)],
            now, now.AddMinutes(5), new SigningCredentials(signingKey, SecurityAlgorithms.EcdsaSha256));
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }
}
