namespace OutsourceCrm.Api.Features.Access;

/// <summary>How any module shows a person it refers to: an account manager, a deal owner, a recruiter.</summary>
public sealed record PersonSummary(Guid Id, string DisplayName, string Email);
