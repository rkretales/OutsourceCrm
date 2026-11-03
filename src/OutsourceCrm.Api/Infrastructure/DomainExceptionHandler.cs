using Microsoft.AspNetCore.Diagnostics;

namespace OutsourceCrm.Api.Infrastructure;

/// <summary>Turns a <see cref="DomainException"/> into a 400 ProblemDetails carrying the rule's message.</summary>
internal sealed class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not DomainException)
        {
            return false;
        }

        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = { Status = StatusCodes.Status400BadRequest, Title = "Business rule violated", Detail = exception.Message },
        });
    }
}
