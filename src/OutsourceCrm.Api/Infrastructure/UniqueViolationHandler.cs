using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace OutsourceCrm.Api.Infrastructure;

/// <summary>
/// Endpoints check uniqueness before saving, but two requests can pass that check at the same time;
/// the database's unique index then refuses the second. That race becomes a 409, like the checked case.
/// </summary>
internal sealed class UniqueViolationHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } })
        {
            return false;
        }

        context.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails =
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Already exists",
                Detail = "Something with the same name already exists. Refresh and try again.",
            },
        });
    }
}
