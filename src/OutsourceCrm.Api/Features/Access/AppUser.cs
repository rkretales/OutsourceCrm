using Microsoft.AspNetCore.Identity;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

public enum UserStatus
{
    Invited,
    Active,
    Deactivated,
}

public enum UserKind
{
    /// <summary>Works for the company and runs it.</summary>
    Internal,

    /// <summary>Works at a client and uses the client portal.</summary>
    Portal,
}

/// <summary>
/// A person who signs in. Email addresses are unique across the whole system, so signing in never
/// needs a company picker; every user still belongs to exactly one company.
/// </summary>
public sealed class AppUser : IdentityUser<Guid>, ICompanyOwned
{
    public Guid CompanyId { get; private set; }
    public string DisplayName { get; private set; } = "";
    public UserKind Kind { get; private set; }

    /// <summary>The client a portal user belongs to; always null for internal users.</summary>
    public Guid? ClientId { get; private set; }

    public bool IsActive { get; private set; } = true;

    /// <summary>Invited until they set a password; Deactivated overrides both. Derived, not stored.</summary>
    public UserStatus Status => !IsActive ? UserStatus.Deactivated : PasswordHash is null ? UserStatus.Invited : UserStatus.Active;

    /// <summary>
    /// Company SSO (ADR 0003) is for the company's own staff who have accepted their invitation; it never stands in
    /// for the one-time invitation, and portal users keep their own passwords.
    /// </summary>
    public bool CanUseCompanySso => Kind == UserKind.Internal && Status == UserStatus.Active;

    private AppUser() { }

    public static AppUser CreateInternal(Guid companyId, string email, string displayName) =>
        Create(companyId, email, displayName, UserKind.Internal, clientId: null);

    public static AppUser CreatePortal(Guid companyId, Guid clientId, string email, string displayName) =>
        Create(companyId, email, displayName, UserKind.Portal, clientId);

    public void Deactivate() => IsActive = false;

    public void Reactivate() => IsActive = true;

    private static AppUser Create(Guid companyId, string email, string displayName, UserKind kind, Guid? clientId) => new()
    {
        Id = Guid.CreateVersion7(),
        CompanyId = companyId,
        UserName = email,
        Email = email,
        EmailConfirmed = true,
        DisplayName = displayName,
        Kind = kind,
        ClientId = clientId,
    };
}
