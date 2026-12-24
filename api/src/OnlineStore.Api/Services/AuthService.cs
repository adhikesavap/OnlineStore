using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OnlineStore.Api.Data;
using OnlineStore.Api.Errors;
using OnlineStore.Api.Models;
using OnlineStore.Api.Models.Dto;

namespace OnlineStore.Api.Services;

public class AuthService(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    IConfiguration configuration)
{
    public async Task<LoginResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = Normalize(request.Email);
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            throw RuleViolationException.Conflict("An account with this email already exists.");

        var user = new User { Email = email, Name = request.Name.Trim() };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        return SignIn(user);
    }

    /// <returns>Null when the email or the password is wrong. The caller must not say which.</returns>
    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = Normalize(request.Email);
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user is null)
            return null;

        var check = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        return check == PasswordVerificationResult.Failed ? null : SignIn(user);
    }

    private LoginResponse SignIn(User user)
    {
        var expires = DateTime.UtcNow.AddDays(7);
        var key = Encoding.ASCII.GetBytes(configuration["ApiSettings:Secret"]!);
        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, user.Id.ToString()),
                new Claim(ClaimTypes.Role, user.Role)
            ]),
            Expires = expires,
            SigningCredentials = new(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        });

        return new LoginResponse(
            handler.WriteToken(token), expires, new UserDto(user.Id, user.Name, user.Email, user.Role));
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
