using System.ComponentModel.DataAnnotations;

namespace OnlineStore.Api.Models;

public class User
{
    public int Id { get; set; }

    /// <summary>Always stored in lower case, so one address can't be registered twice.</summary>
    [MaxLength(256)]
    public required string Email { get; set; }

    [MaxLength(100)]
    public required string Name { get; set; }

    [MaxLength(200)]
    public string PasswordHash { get; set; } = "";

    [MaxLength(20)]
    public string Role { get; set; } = Roles.Customer;
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}
