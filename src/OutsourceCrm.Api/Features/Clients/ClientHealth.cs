using System.Globalization;

namespace OutsourceCrm.Api.Features.Clients;

public enum HealthColour
{
    Green,
    Amber,
    Red,
}

/// <summary>The facts health is judged on, gathered from requests, invoices, deployments, contracts and deals.</summary>
public sealed record HealthSignals(
    int SlaBreaches30Days, int InvoicesOverdue, int InvoicesOverdueOver30Days, int AttritionExits90Days, bool ContractEndingWithoutRenewalDeal);

/// <summary>A colour someone set by hand, with why. It lasts thirty days.</summary>
public sealed record HealthOverride(HealthColour Colour, string Note, DateTimeOffset SetAt)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    public bool IsActiveAt(DateTimeOffset now) => now - SetAt <= Lifetime;
}

public sealed record HealthAssessment(HealthColour Colour, IReadOnlyList<string> Reasons, bool IsOverridden)
{
    // Records compare lists by reference; compare their contents instead, so assessments are equal when they read the same.
    public bool Equals(HealthAssessment? other) =>
        other is not null && Colour == other.Colour && IsOverridden == other.IsOverridden && Reasons.SequenceEqual(other.Reasons);

    public override int GetHashCode() => HashCode.Combine(Colour, IsOverridden, Reasons.Count);
}

/// <summary>How a client account is doing, by the rules in SPEC (Clients): Red, then Amber, then Green, with the reasons. Pure.</summary>
public static class ClientHealth
{
    public static HealthAssessment Assess(HealthSignals signals, HealthOverride? manual = null, DateTimeOffset? now = null)
    {
        if (manual is not null && now is { } at && manual.IsActiveAt(at))
        {
            return new HealthAssessment(manual.Colour, [$"Set by hand: {manual.Note}"], IsOverridden: true);
        }

        var red = new List<string>();
        var amber = new List<string>();
        Judge(signals.SlaBreaches30Days, 2, red, amber, n => Plural(n, "SLA breach", "SLA breaches") + " in the last 30 days");
        Judge(signals.AttritionExits90Days, 2, red, amber, n => n == 1
            ? "1 person resigned or was let go in the last 90 days"
            : Plural(n, "person", "people") + " resigned or were let go in the last 90 days");
        if (signals.InvoicesOverdueOver30Days > 0)
        {
            red.Add(Plural(signals.InvoicesOverdueOver30Days, "invoice", "invoices") + " more than 30 days overdue");
        }
        else if (signals.InvoicesOverdue > 0)
        {
            amber.Add(Plural(signals.InvoicesOverdue, "invoice", "invoices") + " overdue");
        }

        if (signals.ContractEndingWithoutRenewalDeal)
        {
            amber.Add("The contract ends within 60 days and has no open renewal deal");
        }

        return red.Count > 0
            ? new HealthAssessment(HealthColour.Red, [.. red, .. amber], IsOverridden: false)
            : new HealthAssessment(amber.Count > 0 ? HealthColour.Amber : HealthColour.Green, amber, IsOverridden: false);
    }

    /// <summary>One occurrence is Amber; <paramref name="redFrom"/> or more is Red.</summary>
    private static void Judge(int count, int redFrom, List<string> red, List<string> amber, Func<int, string> reason)
    {
        if (count >= redFrom)
        {
            red.Add(reason(count));
        }
        else if (count > 0)
        {
            amber.Add(reason(count));
        }
    }

    private static string Plural(int n, string one, string many) => string.Create(CultureInfo.InvariantCulture, $"{n} {(n == 1 ? one : many)}");
}
