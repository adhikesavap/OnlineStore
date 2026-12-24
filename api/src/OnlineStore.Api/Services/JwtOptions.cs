using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace OnlineStore.Api.Services;

/// <summary>
/// The "Jwt" section of the configuration. The signing key is never in
/// appsettings.json: it comes from user secrets or an environment variable.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; set; } = "";

    [Required]
    public string Audience { get; set; } = "";

    [Required(ErrorMessage = "Jwt:SigningKey is not set. See \"Run it\" in the README.")]
    [MinLength(32, ErrorMessage = "Jwt:SigningKey must be at least 32 characters.")]
    public string SigningKey { get; set; } = "";

    [Range(1, 24 * 60)]
    public int LifetimeMinutes { get; set; } = 60;

    public SymmetricSecurityKey GetSecurityKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}
