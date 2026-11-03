namespace OutsourceCrm.Api.Infrastructure;

/// <summary>
/// A business rule refused the operation. The message is written for the user and becomes the
/// <c>detail</c> of a 400 ProblemDetails response.
/// </summary>
public sealed class DomainException(string message) : Exception(message);

/// <summary>The request clashes with something that already exists (a taken name or email); becomes a 409 ProblemDetails.</summary>
public sealed class ConflictException(string title, string message) : Exception(message)
{
    public string Title { get; } = title;
}

/// <summary>The user is signed in but this particular action is not theirs to take; becomes a 403 ProblemDetails.</summary>
public sealed class AccessDeniedException(string message) : Exception(message);
