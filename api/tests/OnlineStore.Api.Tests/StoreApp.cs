using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using OnlineStore.Api.Data;
using OnlineStore.Api.Models.Dto;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(OnlineStore.Api.Tests.StoreApp))]

namespace OnlineStore.Api.Tests;

/// <summary>
/// The real API on a real SQL Server, which Docker starts for the test run and removes afterwards.
/// All tests share it, so each test makes its own customers and products and never counts on an empty shop.
/// <para>
/// Starting SQL Server takes about half a minute. To skip that, set TEST_SQL_SERVER to the connection
/// string of one that is already running. The tests make their own database there and delete it at the end.
/// </para>
/// </summary>
public sealed class StoreApp : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string SigningKey = "a-signing-key-that-only-the-tests-use";
    private const string AdminEmail = "admin@example.com";
    private const string Password = "only-for-tests-1";

    private readonly string? _runningServer = Environment.GetEnvironmentVariable("TEST_SQL_SERVER");
    private readonly string _database = $"OnlineStoreTests_{Guid.NewGuid():N}";
    private MsSqlContainer? _container;
    private int _lastNumber;

    public async ValueTask InitializeAsync()
    {
        if (_runningServer is null)
        {
            _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
            await _container.StartAsync();
        }

        // The test classes run side by side, and the first to ask would start the app.
        // Start it here instead, so there is only ever one.
        _ = Server;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connection = new SqlConnectionStringBuilder(_runningServer ?? _container!.GetConnectionString())
        {
            InitialCatalog = _database
        };

        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Store", connection.ConnectionString);
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("Setup:MigrateDatabase", "true");
        builder.UseSetting("Setup:AdminEmail", AdminEmail);
        builder.UseSetting("Setup:AdminPassword", Password);
    }

    public override async ValueTask DisposeAsync()
    {
        if (_runningServer is not null)
            await QueryAsync(db => db.Database.EnsureDeletedAsync());

        await base.DisposeAsync();

        if (_container is not null)
            await _container.DisposeAsync();
    }

    /// <summary>A name no other test has used.</summary>
    public string Unique(string name) => $"{name} {Interlocked.Increment(ref _lastNumber)}";

    public string UniqueEmail() => $"customer{Interlocked.Increment(ref _lastNumber)}@example.com";

    public Task<HttpClient> SignInAsAdminAsync() =>
        SignInAsync("/api/auth/login", new LoginRequest(AdminEmail, Password));

    public Task<HttpClient> SignInAsNewCustomerAsync() =>
        SignInAsync("/api/auth/register", new RegisterRequest(UniqueEmail(), "Test Customer", Password));

    public async Task<ProductDto> AddProductAsync(decimal price = 100, int stock = 10, int categoryId = 1, string? name = null)
    {
        using var admin = await SignInAsAdminAsync();
        var response = await admin.PostAsJsonAsync("/api/products",
            new SaveProductRequest(name ?? Unique("Product"), null, price, stock, null, categoryId));
        return await response.ReadAsync<ProductDto>();
    }

    /// <summary>Looks at the database directly, for things the API doesn't show.</summary>
    public async Task<T> QueryAsync<T>(Func<ApplicationDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    private async Task<HttpClient> SignInAsync(string path, object body)
    {
        var client = CreateClient();
        var login = await (await client.PostAsJsonAsync(path, body)).ReadAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        return client;
    }
}
