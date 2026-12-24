using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineStore.Api.Models;
using OnlineStore.Api.Services;

namespace OnlineStore.Api.Data;

/// <summary>
/// Gets the database ready. A hosted service runs after the settings have been
/// checked and before the app takes requests, which is exactly when we want it.
/// </summary>
public class DatabaseSetup(
    IServiceScopeFactory scopes,
    IPasswordHasher<User> passwordHasher,
    IOptions<SetupOptions> options,
    ILogger<DatabaseSetup> logger) : IHostedService
{
    private readonly SetupOptions _setup = options.Value;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (_setup.MigrateDatabase)
            await db.Database.MigrateAsync(cancellationToken);

        await AddAdminAsync(db, cancellationToken);

        if (_setup.AddSampleProducts && !await db.Products.AnyAsync(cancellationToken))
        {
            db.Products.AddRange(SampleProducts.All);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task AddAdminAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_setup.AdminEmail) || string.IsNullOrWhiteSpace(_setup.AdminPassword))
            return;

        var email = AuthService.Normalize(_setup.AdminEmail);
        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
            return;

        var admin = new User { Email = email, Name = "Store admin", Role = Roles.Admin };
        admin.PasswordHash = passwordHasher.HashPassword(admin, _setup.AdminPassword);
        db.Users.Add(admin);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Created the first admin account.");
    }
}
