using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace Noxy.NET.Accounts.API;

public class ApiExceptionHandler(IProblemDetailsService serviceProblemDetails) : IExceptionHandler
{
    private const int SqliteConstraint = 19;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // Anything unrecognized falls through to the default 500 handling.
        if (Map(exception) is not { } mapped) return false;

        httpContext.Response.StatusCode = mapped.Status;

        ProblemDetails details = new() { Status = mapped.Status, Title = mapped.Title };
        if (mapped.Code is not null) details.Extensions[AccountApiConstants.ErrorCodeKey] = mapped.Code;

        return await serviceProblemDetails.TryWriteAsync(new() { HttpContext = httpContext, Exception = exception, ProblemDetails = details });
    }

    private static ApiError? Map(Exception exception)
    {
        return exception switch
        {
            RefusedException refused => new(refused.Status, refused.Message),
            // Two requests made the same row at once: the other one won.
            DbUpdateException { InnerException: SqliteException { SqliteErrorCode: SqliteConstraint } } => new(StatusCodes.Status409Conflict, "Someone else changed this at the same time. Try again."),
            _ => AccountProblems.Map(exception)
        };
    }
}
