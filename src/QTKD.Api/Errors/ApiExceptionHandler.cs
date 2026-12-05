using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace QTKD.Api.Errors;

public sealed class ApiExceptionHandler(IProblemDetailsService writer) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var error = exception switch
        {
            ApiRuleException rule => rule,
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                new ApiRuleException(StatusCodes.Status409Conflict, "duplicate_code", "This code is already in use."),
            _ => null
        };

        if (error is null)
        {
            return false;
        }

        ProblemDetails problem = error.Errors is null ? new ProblemDetails() : new ValidationProblemDetails(error.Errors);
        problem.Status = error.StatusCode;
        problem.Title = error.Message;
        problem.Instance = httpContext.Request.Path;
        problem.Extensions["code"] = error.Code;

        httpContext.Response.StatusCode = error.StatusCode;
        if (!await writer.TryWriteAsync(new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problem }))
        {
            await httpContext.Response.WriteAsJsonAsync(
                problem, problem.GetType(), options: null, contentType: "application/problem+json", cancellationToken: cancellationToken);
        }
        return true;
    }
}
