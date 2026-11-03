using System.Linq.Expressions;
using System.Globalization;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Requests;

public enum RequestCategory
{
    General,
    StaffIssue,
    Replacement,
    BillingQuery,
    Offboarding,
}

/// <summary>Who wrote a message: someone at the company, or someone at the client (through the portal).</summary>
public sealed record MessageAuthor(Guid UserId, bool FromCompany);

public sealed class RequestMessage
{
    public Guid Id { get; private set; }
    public Guid AuthorId { get; private set; }
    public bool FromCompany { get; private set; }
    public string Body { get; private set; } = "";

    /// <summary>A note for the company only. The client never sees it, and it is not a reply.</summary>
    public bool IsInternalNote { get; private set; }

    public DateTimeOffset At { get; private set; }

    private RequestMessage() { }

    internal static RequestMessage Write(MessageAuthor author, string body, bool isInternalNote, DateTimeOffset at) => new()
    {
        Id = Guid.CreateVersion7(),
        AuthorId = author.UserId,
        FromCompany = author.FromCompany,
        Body = Text.Required(body, "body"),
        IsInternalNote = isInternalNote,
        At = at,
    };
}

/// <summary>Something a client asks the company to do or answer, tracked against SLA targets (ADR 0006).</summary>
public sealed class ClientRequest : ICompanyOwned, IClientOwned
{
    public static readonly TimeSpan ReopenWindow = TimeSpan.FromDays(7);

    private readonly List<RequestMessage> _messages = [];
    private readonly List<StatusChange> _history = [];

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid ClientId { get; private set; }
    public string Title { get; private set; } = "";
    public RequestCategory Category { get; private set; }
    public RequestPriority Priority { get; private set; }
    public RequestStatus Status { get; private set; }
    public Guid? AssigneeId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>When someone at the company first answered in public: what stops the first-response clock.</summary>
    public DateTimeOffset? FirstPublicReplyAt { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    /// <summary>When each target was breached, recorded the first time a breach is observed, for reporting.</summary>
    public DateTimeOffset? FirstResponseBreachedAt { get; private set; }

    public DateTimeOffset? ResolutionBreachedAt { get; private set; }

    public int Version { get; private set; }

    public IReadOnlyList<RequestMessage> Messages => _messages;
    public IReadOnlyList<StatusChange> History => _history;

    /// <summary>Still being worked: neither resolved nor closed.</summary>
    public static readonly Expression<Func<ClientRequest, bool>> IsOpen = r => r.Status != RequestStatus.Resolved && r.Status != RequestStatus.Closed;

    private ClientRequest() { }

    public static ClientRequest Raise(
        Guid clientId, string title, RequestCategory category, RequestPriority priority, string body, MessageAuthor author, DateTimeOffset now)
    {
        var request = new ClientRequest
        {
            Id = Guid.CreateVersion7(),
            ClientId = clientId,
            Title = Text.Required(title, "title"),
            Category = category,
            Priority = priority,
            Status = RequestStatus.Open,
            CreatedAt = now,
        };
        request._history.Add(new StatusChange(RequestStatus.Open, now));
        request._messages.Add(RequestMessage.Write(author, body, isInternalNote: false, now));
        // Raised by the company on the client's behalf, the request is its own first response.
        if (author.FromCompany)
        {
            request.FirstPublicReplyAt = now;
        }

        return request;
    }

    /// <summary>
    /// Adds a message. A client's message while waiting on them, or on a request resolved in the last seven days,
    /// opens it again. The company's first public reply stops the first-response clock.
    /// </summary>
    public RequestMessage AddMessage(MessageAuthor author, string body, bool isInternalNote, DateTimeOffset now)
    {
        // Past the reopen window the request is closed, whether or not the hourly watch has got to it yet.
        AutoCloseIfDue(now);
        if (Status == RequestStatus.Closed)
        {
            throw new DomainException("This request is closed. Raise a new one.");
        }

        if (isInternalNote && !author.FromCompany)
        {
            throw new DomainException("Only the company can write internal notes.");
        }

        var message = RequestMessage.Write(author, body, isInternalNote, now);
        _messages.Add(message);
        if (author.FromCompany && !isInternalNote)
        {
            FirstPublicReplyAt ??= now;
        }

        if (!author.FromCompany && Status is RequestStatus.WaitingOnClient or RequestStatus.Resolved)
        {
            MoveTo(RequestStatus.Open, now);
        }

        Version++;
        return message;
    }

    public void MoveTo(RequestStatus status, DateTimeOffset now)
    {
        if (status == Status)
        {
            throw new DomainException(string.Create(CultureInfo.InvariantCulture, $"The request is already {Status}."));
        }

        switch (Status, status)
        {
            case (RequestStatus.Closed, _):
                throw new DomainException("A closed request is final.");
            case (_, RequestStatus.WaitingOnClient) when !_messages.Any(m => m.FromCompany && !m.IsInternalNote && m.At >= _history[^1].At):
                throw new DomainException("Reply to the client before waiting on them, so they know what is needed.");
            case (RequestStatus.Resolved, RequestStatus.Open or RequestStatus.InProgress) when now - ResolvedAt >= ReopenWindow:
                throw new DomainException("A request can be reopened only within seven days of being resolved. Raise a new one.");
            case (RequestStatus.Resolved, RequestStatus.WaitingOnClient):
                throw new DomainException("Reopen the request before waiting on the client.");
            case (not RequestStatus.Resolved, RequestStatus.Closed):
                throw new DomainException("Resolve the request before closing it.");
        }

        Status = status;
        ResolvedAt = status == RequestStatus.Resolved ? now : status == RequestStatus.Closed ? ResolvedAt : null;
        _history.Add(new StatusChange(status, now));
        Version++;
    }

    /// <summary>Closes a request resolved seven days ago or more. Returns whether it closed.</summary>
    public bool AutoCloseIfDue(DateTimeOffset now)
    {
        if (Status != RequestStatus.Resolved || ResolvedAt is not { } resolved || now - resolved < ReopenWindow)
        {
            return false;
        }

        MoveTo(RequestStatus.Closed, now);
        return true;
    }

    /// <summary>Changes the priority while the request is being worked; a resolved request's SLA results stand as they were.</summary>
    public void ChangePriority(RequestPriority priority)
    {
        if (Status is RequestStatus.Resolved or RequestStatus.Closed)
        {
            throw new DomainException("A resolved request keeps the priority it was resolved at. Reopen it to change the priority.");
        }

        Priority = priority;
        Version++;
    }

    public void Assign(Guid? assigneeId)
    {
        AssigneeId = assigneeId;
        Version++;
    }

    /// <summary>Records any breach the history shows as of <paramref name="now"/>, at the moment the target was passed.</summary>
    public bool RecordBreachesAsOf(SlaTargets targets, DateTimeOffset now)
    {
        var first = SlaClock.FirstResponse(_history, FirstPublicReplyAt, now, targets.FirstResponse);
        var resolution = SlaClock.Resolution(_history, now, targets.Resolution);
        return RecordBreaches(Passed(first), Passed(resolution));

        static DateTimeOffset? Passed(SlaReading reading) => reading.State is SlaState.Breached or SlaState.Missed ? reading.BreachedAt : null;
    }

    /// <summary>Records breaches the first time they are seen. A later priority change cannot erase one (ADR 0006).</summary>
    public bool RecordBreaches(DateTimeOffset? firstResponseBreachedAt, DateTimeOffset? resolutionBreachedAt)
    {
        var changed = (FirstResponseBreachedAt is null && firstResponseBreachedAt is not null) || (ResolutionBreachedAt is null && resolutionBreachedAt is not null);
        FirstResponseBreachedAt ??= firstResponseBreachedAt;
        ResolutionBreachedAt ??= resolutionBreachedAt;
        if (changed)
        {
            Version++;
        }

        return changed;
    }
}
