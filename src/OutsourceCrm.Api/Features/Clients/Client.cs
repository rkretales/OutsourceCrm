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

    public IReadOnlyCollection<AccountTeamMember> AccountTeam => _accountTeam;

    private Client() { }

    public static Client Create(string name, ClientStatus status, Guid accountManagerId, DateTimeOffset now)
    {
        var client = new Client { Id = Guid.CreateVersion7(), Name = name.Trim(), Status = status, CreatedAt = now };
        client.AssignAccountManager(accountManagerId);
        return client;
    }

    public void Describe(string? industry, string? country, string? website)
    {
        Industry = Blank(industry);
        Country = Blank(country)?.ToUpperInvariant();
        Website = Blank(website);
    }

    public void Rename(string name) => Name = name.Trim();

    public void ChangeStatus(ClientStatus status) => Status = status;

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
        foreach (var userId in wanted)
        {
            AddToTeam(userId);
        }
    }

    private void AddToTeam(Guid userId)
    {
        if (_accountTeam.All(m => m.UserId != userId))
        {
            _accountTeam.Add(new AccountTeamMember(Id, userId));
        }
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>An internal user on a client's account team.</summary>
public sealed class AccountTeamMember(Guid clientId, Guid userId)
{
    public Guid ClientId { get; private set; } = clientId;
    public Guid UserId { get; private set; } = userId;
}
