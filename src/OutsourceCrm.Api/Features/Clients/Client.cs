using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Clients;

public enum ClientStatus
{
    /// <summary>A business with an open new-client deal that has not yet been won.</summary>
    Prospect,

    /// <summary>Buys staff from the company.</summary>
    Active,

    /// <summary>No longer buys staff; kept for history and reporting.</summary>
    Former,
}

/// <summary>A business that buys staff from the company. Its account team decides who sees it under the Assigned data scope.</summary>
public sealed class Client : ICompanyOwned
{
    private readonly List<AccountTeamMember> _accountTeam = [];

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public string Name { get; private set; } = "";
    public ClientStatus Status { get; private set; }
    public string? Industry { get; private set; }

    /// <summary>ISO 3166-1 alpha-2 country code.</summary>
    public string? Country { get; private set; }

    public string? Website { get; private set; }
    public Guid AccountManagerId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Concurrency token: every change moves it on, so of two racing edits the second is a conflict.</summary>
    public int Version { get; private set; }

    /// <summary>A colour someone set by hand, with why, for thirty days.</summary>
    public HealthColour? HealthOverrideColour { get; private set; }

    public string? HealthOverrideNote { get; private set; }
    public DateTimeOffset? HealthOverrideSetAt { get; private set; }

    public HealthOverride? HealthOverride =>
        HealthOverrideColour is { } colour && HealthOverrideSetAt is { } at ? new HealthOverride(colour, HealthOverrideNote ?? "", at) : null;

    public IReadOnlyCollection<AccountTeamMember> AccountTeam => _accountTeam;

    private Client() { }

    public static Client Create(string name, ClientStatus status, Guid accountManagerId, DateTimeOffset now)
    {
        var client = new Client { Id = Guid.CreateVersion7(), Name = Text.Required(name, "name"), Status = status, CreatedAt = now };
        client.AssignAccountManager(accountManagerId);
        return client;
    }

    public void Describe(string? industry, string? country, string? website)
    {
        Industry = Text.OrNull(industry);
        Country = Text.OrNull(country)?.ToUpperInvariant();
        Website = Text.OrNull(website);
        Version++;
    }

    public void Rename(string name)
    {
        Name = Text.Required(name, "name");
        Version++;
    }

    public void ChangeStatus(ClientStatus status)
    {
        Status = status;
        Version++;
    }

    /// <summary>The account manager is always on the account team; a previous one stays until removed.</summary>
    public void AssignAccountManager(Guid userId)
    {
        AccountManagerId = userId;
        AddToTeam(userId);
    }

    /// <summary>Sets the whole account team. The account manager cannot be left out.</summary>
    public void ReplaceTeam(IEnumerable<Guid> userIds)
    {
        var wanted = userIds.Append(AccountManagerId).ToHashSet();
        _accountTeam.RemoveAll(m => !wanted.Contains(m.UserId));
        Version++;
        foreach (var userId in wanted)
        {
            AddToTeam(userId);
        }
    }

    public void JoinTeam(Guid userId) => AddToTeam(userId);

    private void AddToTeam(Guid userId)
    {
        if (_accountTeam.All(m => m.UserId != userId))
        {
            _accountTeam.Add(new AccountTeamMember(Id, userId));
        }

        Version++;
    }

    /// <summary>Sets the client's health by hand for thirty days. The note says why, for whoever looks next.</summary>
    public void OverrideHealth(HealthColour colour, string note, DateTimeOffset now)
    {
        HealthOverrideColour = colour;
        HealthOverrideNote = OutsourceCrm.Api.Infrastructure.Text.Required(note, "note");
        HealthOverrideSetAt = now;
        Version++;
    }
}

/// <summary>An internal user on a client's account team.</summary>
public sealed class AccountTeamMember(Guid clientId, Guid userId)
{
    public Guid ClientId { get; private set; } = clientId;
    public Guid UserId { get; private set; } = userId;
}
