using System.ComponentModel.DataAnnotations;

namespace OnlineStore.Api.Models.Dto;

// There is no role here on purpose: everyone who signs up is a customer.
public record RegisterRequest(
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, StringLength(100)] string Name,
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public record LoginRequest(
    [Required] string Email,
    [Required] string Password);

public record UserDto(int Id, string Name, string Email, string Role);

public record LoginResponse(string Token, DateTime ExpiresAtUtc, UserDto User);
