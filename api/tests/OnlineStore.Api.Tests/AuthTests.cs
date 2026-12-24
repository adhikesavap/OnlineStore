using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OnlineStore.Api.Models;
using OnlineStore.Api.Models.Dto;

namespace OnlineStore.Api.Tests;

public class AuthTests(StoreApp app)
{
    [Fact]
    public async Task Asking_for_the_admin_role_still_makes_a_customer()
    {
        using var client = app.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register",
            new { email = app.UniqueEmail(), name = "Sneaky", password = "long enough", role = "Admin" });

        Assert.Equal(Roles.Customer, (await response.ReadAsync<LoginResponse>()).User.Role);
    }

    [Fact]
    public async Task The_database_never_holds_the_password()
    {
        const string password = "correct horse battery";
        var email = app.UniqueEmail();
        using var client = app.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "Asha", password));

        Assert.DoesNotContain(password, await response.Content.ReadAsStringAsync());
        var saved = await app.QueryAsync(db => db.Users.SingleAsync(u => u.Email == email));
        Assert.NotEmpty(saved.PasswordHash);
        Assert.DoesNotContain(password, saved.PasswordHash);
    }

    [Fact]
    public async Task The_same_email_cannot_register_twice_even_in_capitals()
    {
        var email = app.UniqueEmail();
        using var client = app.CreateClient();
        await (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "First", "long enough")))
            .ReadAsync<LoginResponse>();

        var again = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(email.ToUpperInvariant(), "Second", "long enough"));

        Assert.Equal("An account with this email already exists.",
            (await again.AssertProblemAsync(HttpStatusCode.Conflict)).Detail);
    }

    [Fact]
    public async Task Login_works_and_does_not_say_which_part_was_wrong()
    {
        var email = app.UniqueEmail();
        using var client = app.CreateClient();
        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "Asha", "long enough"));

        var right = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "long enough"));
        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "not this one"));
        var wrongEmail = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("nobody@example.com", "long enough"));

        Assert.Equal(email, (await right.ReadAsync<LoginResponse>()).User.Email);
        Assert.Equal(
            (await wrongPassword.AssertProblemAsync(HttpStatusCode.Unauthorized)).Detail,
            (await wrongEmail.AssertProblemAsync(HttpStatusCode.Unauthorized)).Detail);
    }

    [Theory]
    [InlineData("not-an-email", "long enough")]
    [InlineData("fine@example.com", "short")]
    public async Task Bad_details_are_refused(string email, string password)
    {
        using var client = app.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "Asha", password));
        await response.AssertProblemAsync(HttpStatusCode.BadRequest);
    }

    public static TheoryData<string, SecurityTokenDescriptor> FakeTokens() => new()
    {
        { "signed with another key", AdminToken(token => token.SigningCredentials = Sign("some-other-key-that-is-long-enough!!")) },
        { "not signed", AdminToken(token => token.SigningCredentials = null) },
        { "from another issuer", AdminToken(token => token.Issuer = "SomeoneElse") },
        { "for another audience", AdminToken(token => token.Audience = "SomewhereElse") },
        { "expired", AdminToken(token =>
            {
                token.IssuedAt = token.NotBefore = DateTime.UtcNow.AddHours(-2);
                token.Expires = DateTime.UtcNow.AddHours(-1);
            })
        }
    };

    [Theory]
    [MemberData(nameof(FakeTokens), DisableDiscoveryEnumeration = true)]
    public async Task A_token_we_did_not_issue_is_refused(string because, SecurityTokenDescriptor token)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await DeleteAProductWith(token));
        _ = because; // shown in the test name
    }

    [Fact]
    public async Task The_same_token_works_when_nothing_is_wrong_with_it()
    {
        // Proves the test above fails for the reason it says, not because the token is malformed.
        // 404 means the token was accepted and the API went looking for the product.
        Assert.Equal(HttpStatusCode.NotFound, await DeleteAProductWith(AdminToken(_ => { })));
    }

    [Theory]
    [InlineData("")]
    [InlineData("too short")]
    public void The_app_will_not_start_without_a_strong_signing_key(string key)
    {
        using var badlyConfigured = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            host.UseSetting("Jwt:SigningKey", key);
        });

        var error = Assert.Throws<OptionsValidationException>(() => badlyConfigured.CreateClient());
        Assert.Contains("Jwt:SigningKey", error.Message);
    }

    private async Task<HttpStatusCode> DeleteAProductWith(SecurityTokenDescriptor token)
    {
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", new JsonWebTokenHandler().CreateToken(token));
        return (await client.DeleteAsync($"/api/products/{int.MaxValue}")).StatusCode;
    }

    private static SecurityTokenDescriptor AdminToken(Action<SecurityTokenDescriptor> change)
    {
        var token = new SecurityTokenDescriptor
        {
            Issuer = "OnlineStore",
            Audience = "OnlineStore",
            Expires = DateTime.UtcNow.AddMinutes(5),
            Claims = new Dictionary<string, object> { ["sub"] = "1", ["role"] = Roles.Admin },
            SigningCredentials = Sign(StoreApp.SigningKey)
        };
        change(token);
        return token;
    }

    private static SigningCredentials Sign(string key) =>
        new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256);
}
