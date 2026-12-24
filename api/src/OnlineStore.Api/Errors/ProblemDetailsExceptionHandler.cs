using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace OnlineStore.Api.Errors;

/// <summary>
/// Turns the exceptions we expect into a 4xx with a readable message.
/// Anything else falls through to a plain 500 that reveals nothing.
/// </summary>
public class ProblemDetailsExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    // SQL Server: 2601 = duplicate row in a unique index, 2627 = unique constraint broken.
    private const int DuplicateIndexRow = 2601;
    private const int UniqueConstraint = 2627;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        (int Status, string Detail)? known = exception switch
        {
            RuleViolationException rule => (rule.StatusCode, rule.Message),
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict,
                "Someone else changed this after you opened it. Close it and open it again to see their changes."),
            DbUpdateException { InnerException: SqlException { Number: DuplicateIndexRow or UniqueConstraint } } =>
                (StatusCodes.Status409Conflict, "That name or email is already in use."),
            _ => null
        };

        if (known is not { } problem)
            return false;

        context.Response.StatusCode = problem.Status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Status = problem.Status, Detail = problem.Detail }
        });
    }
}
