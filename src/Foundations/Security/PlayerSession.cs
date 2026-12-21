using System.IdentityModel.Tokens.Jwt;
using Joelitaire.Foundations.Shared;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace Joelitaire.Foundations.Security;

public sealed class PlayerSession(SymmetricSecurityKey key, IWebHostEnvironment environment)
{
    internal const string CookieName = "joelitaire.session";
    internal const string Issuer = "Joelitaire";

    public const string StampClaim = "joelitaire_stamp";

    public void Start(HttpContext context, string userId, string stamp) =>
        Write(context, userId, stamp, DateTimeOffset.UtcNow);

    public void Refresh(HttpContext context, string userId, string stamp)
    {
        var issued = long.Parse(context.User.FindFirstValue(JwtRegisteredClaimNames.Iat)!,
            System.Globalization.CultureInfo.InvariantCulture);
        Write(context, userId, stamp, DateTimeOffset.FromUnixTimeSeconds(issued));
    }

    private void Write(HttpContext context, string userId, string stamp, DateTimeOffset now)
    {
        var expires = now.UtcDateTime.AddHours(1);
        var token = new JwtSecurityToken(Issuer, Issuer,
            [new Claim(PlayerClaims.Subject, userId), new Claim(StampClaim, stamp), new Claim(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64)],
            expires: expires, signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        var options = CookieOptions(context);
        options.Expires = expires;
        context.Response.Cookies.Append(CookieName, new JwtSecurityTokenHandler().WriteToken(token), options);
    }

    public void End(HttpContext context) => context.Response.Cookies.Delete(CookieName, CookieOptions(context));

    private CookieOptions CookieOptions(HttpContext context) => new()
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment() || context.Request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = "/api"
    };

    public static bool IsRecent(ClaimsPrincipal user, TimeSpan maximumAge)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return long.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Iat), out var issued) &&
            issued <= now && issued >= now - (long)maximumAge.TotalSeconds;
    }

    public static string UserId(ClaimsPrincipal user) => user.FindFirstValue(PlayerClaims.Subject)!;
}
