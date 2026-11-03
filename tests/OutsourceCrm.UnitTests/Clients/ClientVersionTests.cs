using OutsourceCrm.Api.Features.Clients;

namespace OutsourceCrm.UnitTests.Clients;

public sealed class ClientVersionTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 9, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Every_change_to_a_client_moves_its_version_on_so_a_lost_race_is_a_conflict()
    {
        var client = Client.Create("Brightwater Logistics", ClientStatus.Active, Guid.CreateVersion7(), Now);
        var changes = new Action[]
        {
            () => client.Describe("Logistics", "SG", null),
            () => client.Rename("Brightwater Freight"),
            () => client.ChangeStatus(ClientStatus.Former),
            () => client.AssignAccountManager(Guid.CreateVersion7()),
            () => client.ReplaceTeam([]),
            () => client.JoinTeam(Guid.CreateVersion7()),
            () => client.OverrideHealth(HealthColour.Green, "Payment promised on a call", Now),
        };

        foreach (var change in changes)
        {
            var before = client.Version;
            change();
            client.Version.ShouldBeGreaterThan(before);
        }
    }
}
