using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Noxy.NET.IdleGame.Contract;
using Noxy.NET.IdleGame.Domain;

namespace Noxy.NET.IdleGame.API;

public class ApiExceptionHandler(IProblemDetailsService serviceProblemDetails) : IExceptionHandler
{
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
        if (exception is not GameRefusedException refused) return AccountProblems.Map(exception);

        int status = refused.Refusal == GameRefusalEnum.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status409Conflict;

        return new(status, "The action was refused.", refused.Refusal.ToString());
    }
}
