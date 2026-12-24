namespace OnlineStore.Api.Errors;

/// <summary>
/// Thrown when a request is well formed but breaks a rule of the shop,
/// such as an item being out of stock. The message is shown to the user.
/// </summary>
public class RuleViolationException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;

    public static RuleViolationException BadRequest(string message) =>
        new(StatusCodes.Status400BadRequest, message);

    public static RuleViolationException Conflict(string message) =>
        new(StatusCodes.Status409Conflict, message);
}
