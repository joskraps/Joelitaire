using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Joelitaire.Foundations.Security;

public static class PlayerSecurity
{
    public static void AddSecurity(WebApplicationBuilder builder)
    {
        var configured = builder.Configuration["Auth:SigningKey"];
        var bytes = configured is not null ? Convert.FromBase64String(configured)
            : builder.Environment.IsDevelopment() ? RandomNumberGenerator.GetBytes(32)
            : throw new InvalidOperationException("Configure Auth:SigningKey for JWT signing.");
        if (bytes.Length < 32)
            throw new InvalidOperationException("Auth:SigningKey must contain at least 32 bytes.");

        var key = new SymmetricSecurityKey(bytes);
        builder.Services.AddSingleton(new PlayerSession(key, builder.Environment));
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = PlayerSession.Issuer,
                    ValidAudience = PlayerSession.Issuer,
                    IssuerSigningKey = key,
                    ClockSkew = TimeSpan.Zero
                };
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        context.Token = context.Request.Cookies[PlayerSession.CookieName];
                        return Task.CompletedTask;
                    }
                };
            });
        builder.Services.AddAuthorization();
    }
}
