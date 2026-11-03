namespace OutsourceCrm.Api.Features.Requests;

public enum RequestStatus
{
    Open,
    InProgress,
    WaitingOnClient,
    Resolved,
    Closed,
}

public enum RequestPriority
{
    P1,
    P2,
    P3,
    P4,
}

public enum SlaState
{
    OnTrack,
    AtRisk,
    Breached,
    Met,
    Missed,
}

/// <summary>A request entering a status at a moment: the history the SLA clock replays (ADR 0006). The first entry is the creation.</summary>
public sealed record StatusChange(RequestStatus Status, DateTimeOffset At);

public sealed record SlaTarget(TimeSpan Duration);

/// <summary>Targets a contract sets for one priority, in place of the defaults.</summary>
public sealed record SlaOverride(RequestPriority Priority, int FirstResponseHours, int ResolutionHours);

public sealed record SlaTargets(SlaTarget FirstResponse, SlaTarget Resolution)
{
    private static readonly Dictionary<RequestPriority, (int FirstResponse, int Resolution)> Defaults = new()
    {
        [RequestPriority.P1] = (1, 8),
        [RequestPriority.P2] = (4, 24),
        [RequestPriority.P3] = (8, 72),
        [RequestPriority.P4] = (24, 120),
    };

    public static SlaTargets For(RequestPriority priority, IEnumerable<SlaOverride> overrides)
    {
        var (first, resolution) = overrides.FirstOrDefault(o => o.Priority == priority) is { } o
            ? (o.FirstResponseHours, o.ResolutionHours)
            : Defaults[priority];
        return new SlaTargets(new SlaTarget(TimeSpan.FromHours(first)), new SlaTarget(TimeSpan.FromHours(resolution)));
    }
}

/// <summary>Time counted against a target, the resulting state, and when it was (or will be) breached, if it was.</summary>
public sealed record SlaReading(TimeSpan Elapsed, SlaState State, DateTimeOffset? BreachedAt);

/// <summary>
/// Works out SLA time by replaying a request's status history against now (ADR 0006): 24/7 from creation, paused
/// while waiting on the client. Nothing is stored, so the answer is always consistent with the history. Pure.
/// </summary>
public static class SlaClock
{
    private const double AtRiskShare = 0.8;

    /// <summary>The resolution clock: stops at Resolved, resumes on reopening.</summary>
    public static SlaReading Resolution(IReadOnlyList<StatusChange> history, DateTimeOffset now, SlaTarget target)
    {
        var stopped = history.Count > 0 && history[^1].Status is RequestStatus.Resolved or RequestStatus.Closed;
        var counting = Counting(history, now, s => s is RequestStatus.Open or RequestStatus.InProgress);
        return Read(counting, stopped, target);
    }

    /// <summary>
    /// The first-response clock: stops at the first public reply by the company. It counts only while the request is
    /// open or in progress, so a request resolved without a reply stops it too.
    /// </summary>
    public static SlaReading FirstResponse(
        IReadOnlyList<StatusChange> history, DateTimeOffset? firstPublicReply, DateTimeOffset now, SlaTarget target)
    {
        var until = firstPublicReply ?? now;
        var counting = Counting(history, until, s => s is RequestStatus.Open or RequestStatus.InProgress);
        var stopped = firstPublicReply is not null || (history.Count > 0 && history[^1].Status is RequestStatus.Resolved or RequestStatus.Closed);
        return Read(counting, stopped, target);
    }

    /// <summary>The stretches of time, up to <paramref name="until"/>, that count against the clock.</summary>
    private static List<(DateTimeOffset From, DateTimeOffset To)> Counting(IReadOnlyList<StatusChange> history, DateTimeOffset until, Func<RequestStatus, bool> counts)
    {
        var spans = new List<(DateTimeOffset, DateTimeOffset)>();
        for (var i = 0; i < history.Count; i++)
        {
            var from = history[i].At;
            var to = i + 1 < history.Count ? history[i + 1].At : until;
            if (to > until)
            {
                to = until;
            }

            if (counts(history[i].Status) && to > from)
            {
                spans.Add((from, to));
            }
        }

        return spans;
    }

    private static SlaReading Read(List<(DateTimeOffset From, DateTimeOffset To)> counting, bool stopped, SlaTarget target)
    {
        var elapsed = counting.Aggregate(TimeSpan.Zero, (sum, span) => sum + (span.To - span.From));
        var breachedAt = BreachMoment(counting, target.Duration);
        var state = (stopped, elapsed > target.Duration) switch
        {
            (true, false) => SlaState.Met,
            (true, true) => SlaState.Missed,
            (false, true) => SlaState.Breached,
            _ when elapsed.Ticks >= target.Duration.Ticks * AtRiskShare => SlaState.AtRisk,
            _ => SlaState.OnTrack,
        };
        return new SlaReading(elapsed, state, breachedAt);
    }

    /// <summary>The moment the counted time passed the target, if it has.</summary>
    private static DateTimeOffset? BreachMoment(List<(DateTimeOffset From, DateTimeOffset To)> counting, TimeSpan target)
    {
        var left = target;
        foreach (var (from, to) in counting)
        {
            if (to - from > left)
            {
                return from + left;
            }

            left -= to - from;
        }

        return null;
    }
}
