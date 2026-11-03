using Microsoft.AspNetCore.Identity;

namespace OutsourceCrm.Api.Infrastructure;

/// <summary>Input that failed a rule tied to one request field; becomes a 400 ValidationProblem keyed by that field.</summary>
public sealed class FieldValidationException(string field, IReadOnlyList<string> messages)
    : Exception(string.Join(" ", messages))
{
    public string Field { get; } = field;
    public IReadOnlyList<string> Messages { get; } = messages;
}

public static class IdentityResults
{
    /// <summary>Turns a failed Identity operation into a validation error on <paramref name="field"/>.</summary>
    public static void ThrowIfFailed(this IdentityResult result, string field)
    {
        if (!result.Succeeded)
        {
            throw new FieldValidationException(field, [.. result.Errors.Select(e => e.Description)]);
        }
    }
}

/// <summary>Length over composition rules, as NIST SP 800-63B recommends.</summary>
public static class PasswordPolicy
{
    public const int MinimumLength = 12;
}
