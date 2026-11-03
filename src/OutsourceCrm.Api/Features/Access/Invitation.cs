using System.Security.Cryptography;
using System.Text;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Access;

/// <summary>
/// A one-time link that lets an invited user set their password. Only a hash of the token is stored,
/// so a database leak does not hand out working links.
/// </summary>
public sealed class Invitation : ICompanyOwned
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = "";
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? AcceptedAt { get; private set; }

    private Invitation() { }

    /// <summary>Creates the invitation and returns the raw token, which is shown once and never stored.</summary>
    public static (Invitation Invitation, string Token) Issue(AppUser user, DateTimeOffset now)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var invitation = new Invitation
        {
            Id = Guid.CreateVersion7(),
            CompanyId = user.CompanyId,
            UserId = user.Id,
            TokenHash = Hash(token),
            ExpiresAt = now + Lifetime,
        };
        return (invitation, token);
    }

    public bool IsUsable(DateTimeOffset now) => AcceptedAt is null && now < ExpiresAt;

    public void Accept(DateTimeOffset now) => AcceptedAt = now;

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
