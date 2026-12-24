using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineStore.Api.Models;
using OnlineStore.Api.Services;

namespace OnlineStore.Api.Data;

/// <summary>Gets the database ready before the app takes requests.</summary>
public class DatabaseSetup(
    ApplicationDbContext db,
    IPasswordHasher<User> passwordHasher,
    IOptions<SetupOptions> options,
    ILogger<DatabaseSetup> logger)
{
    private readonly SetupOptions _setup = options.Value;

    public async Task RunAsync()
    {
        if (_setup.MigrateDatabase)
            await db.Database.MigrateAsync();

        await AddAdminAsync();
    }

    private async Task AddAdminAsync()
    {
        if (string.IsNullOrWhiteSpace(_setup.AdminEmail) || string.IsNullOrWhiteSpace(_setup.AdminPassword))
            return;

        var email = AuthService.Normalize(_setup.AdminEmail);
        if (await db.Users.AnyAsync(u => u.Email == email))
            return;

        var admin = new User { Email = email, Name = "Store admin", Role = Roles.Admin };
        admin.PasswordHash = passwordHasher.HashPassword(admin, _setup.AdminPassword);
        db.Users.Add(admin);
        await db.SaveChangesAsync();
        logger.LogInformation("Created the first admin account.");
    }
}
