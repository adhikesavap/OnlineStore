using System.Globalization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OnlineStore.Api.Models;

namespace OnlineStore.Api.Services;

public class TokenService(IOptions<JwtOptions> options, TimeProvider clock)
{
    // Short names from the JWT standard. Program.cs tells ASP.NET Core to read the same ones.
    public const string UserIdClaim = JwtRegisteredClaimNames.Sub;
    public const string NameClaim = JwtRegisteredClaimNames.Name;
    public const string RoleClaim = "role";

    public (string Token, DateTime ExpiresAtUtc) Create(User user)
    {
        var jwt = options.Value;
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(jwt.LifetimeMinutes);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            Claims = new Dictionary<string, object>
            {
                [UserIdClaim] = user.Id.ToString(CultureInfo.InvariantCulture),
                [NameClaim] = user.Name,
                [RoleClaim] = user.Role
            },
            SigningCredentials = new SigningCredentials(jwt.GetSecurityKey(), SecurityAlgorithms.HmacSha256)
        });

        return (token, expires);
    }
}
