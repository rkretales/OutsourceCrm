using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace OutsourceCrm.Api.Infrastructure;

/// <summary>
/// Maps rule failures to ProblemDetails: a <see cref="DomainException"/> is a 400 with its message as
/// <c>detail</c>, a <see cref="FieldValidationException"/> a 400 ValidationProblem keyed by field, a
/// <see cref="ConflictException"/> a 409, and an <see cref="AccessDeniedException"/> a 403.
/// </summary>
internal sealed class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails? problem = exception switch
        {
            FieldValidationException invalid => new HttpValidationProblemDetails(
                new Dictionary<string, string[]> { [invalid.Field] = [.. invalid.Messages] }) { Status = StatusCodes.Status400BadRequest },
            DomainException => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest, Title = "Business rule violated", Detail = exception.Message,
            },
            ConflictException conflict => new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict, Title = conflict.Title, Detail = exception.Message,
            },
            AccessDeniedException => new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden, Title = "Not allowed", Detail = exception.Message,
            },
            _ => null,
        };
        if (problem is null)
        {
            return false;
        }

        context.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, Exception = exception, ProblemDetails = problem });
    }
}
