namespace OutsourceCrm.Api.Infrastructure;

/// <summary>
/// A business rule refused the operation. The message is written for the user and becomes the
/// <c>detail</c> of a 400 ProblemDetails response.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
