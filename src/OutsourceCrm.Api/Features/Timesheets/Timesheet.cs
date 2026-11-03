using System.Linq.Expressions;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Timesheets;

public enum TimesheetStatus
{
    Draft,
    Submitted,
    Approved,
    Rejected,
}

/// <summary>One staff member's daily hours for one Monday-to-Sunday week on one deployment, sent to the client for approval.</summary>
public sealed class Timesheet : ICompanyOwned, IClientOwned
{
    public const decimal LongWeekHours = 50m;

    public Guid Id { get; private set; }
    public Guid CompanyId { get; private set; }
    public Guid ClientId { get; private set; }
    public Guid DeploymentId { get; private set; }

    /// <summary>The Monday the week starts on.</summary>
    public DateOnly WeekStart { get; private set; }

    /// <summary>Hours for Monday to Sunday, in that order.</summary>
    public decimal[] Hours { get; private set; } = new decimal[7];

    public TimesheetStatus Status { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? RejectionComment { get; private set; }

    /// <summary>Approved by the company's rules because the client did not act in time, not by the client.</summary>
    public bool DeemedApproved { get; private set; }

    /// <summary>For each day, the invoice that billed its hours, if one has. Voiding an invoice clears its days.</summary>
    public Guid?[] InvoicedBy { get; private set; } = new Guid?[7];

    public int Version { get; private set; }

    public decimal TotalHours => Hours.Sum();

    /// <summary>Approved days with hours that no invoice has billed yet, up to <paramref name="lastDay"/>.</summary>
    public IEnumerable<(DateOnly Day, decimal Hours)> UnbilledDaysUpTo(DateOnly lastDay) =>
        Status != TimesheetStatus.Approved
            ? []
            : Enumerable.Range(0, 7)
                .Where(d => Hours[d] > 0 && InvoicedBy[d] is null && WeekStart.AddDays(d) <= lastDay)
                .Select(d => (WeekStart.AddDays(d), Hours[d]));

    /// <summary>Records that <paramref name="invoiceId"/> bills the given days.</summary>
    public void MarkInvoiced(Guid invoiceId, IEnumerable<DateOnly> days)
    {
        var billed = InvoicedBy.ToArray();
        foreach (var day in days)
        {
            billed[day.DayNumber - WeekStart.DayNumber] = invoiceId;
        }

        InvoicedBy = billed;
        Version++;
    }

    /// <summary>Frees the days an invoice billed, when that invoice is rebuilt or voided.</summary>
    public void ReleaseInvoice(Guid invoiceId)
    {
        InvoicedBy = [.. InvoicedBy.Select(id => id == invoiceId ? null : id)];
        Version++;
    }

    /// <summary>What the client sees: anything sent to them. Drafts are the company's own business.</summary>
    public static readonly Expression<Func<Timesheet, bool>> VisibleToClient = t => t.Status != TimesheetStatus.Draft;

    /// <summary>More than 50 hours: accepted, but shown with a warning.</summary>
    public bool IsLongWeek => TotalHours > LongWeekHours;

    private Timesheet() { }

    public static Timesheet Start(Guid deploymentId, Guid clientId, DateOnly weekStart, WorkPeriod period, DateOnly today)
    {
        if (weekStart.DayOfWeek != DayOfWeek.Monday)
        {
            throw new FieldValidationException("weekStart", ["A timesheet week starts on a Monday."]);
        }

        if (weekStart > today)
        {
            throw new FieldValidationException("weekStart", ["This week has not started yet."]);
        }

        if (!Enumerable.Range(0, 7).Any(day => period.Covers(weekStart.AddDays(day))))
        {
            throw new FieldValidationException("weekStart", ["The deployment does not cover any day of this week."]);
        }

        return new Timesheet { Id = Guid.CreateVersion7(), DeploymentId = deploymentId, ClientId = clientId, WeekStart = weekStart };
    }

    /// <summary>Replaces the week's hours. Days the deployment does not cover, and days still to come, have none.</summary>
    public void SetHours(IReadOnlyList<decimal> hours, WorkPeriod period, DateOnly today)
    {
        EnsureDraft();
        if (hours.Count != 7)
        {
            throw new FieldValidationException("hours", ["Give hours for each day from Monday to Sunday."]);
        }

        for (var day = 0; day < 7; day++)
        {
            if (hours[day] is < 0 or > 24 || decimal.Round(hours[day], 2) != hours[day])
            {
                throw new FieldValidationException($"hours[{day}]", ["Hours for a day are between 0 and 24, with at most two decimals."]);
            }

            if (hours[day] > 0 && !period.Covers(WeekStart.AddDays(day)))
            {
                throw new FieldValidationException($"hours[{day}]", ["The deployment does not cover this day, so it has no hours."]);
            }

            if (hours[day] > 0 && WeekStart.AddDays(day) > today)
            {
                throw new FieldValidationException($"hours[{day}]", ["This day has not happened yet."]);
            }
        }

        Hours = [.. hours];
        Version++;
    }

    /// <summary>Sends the week to the client. The deployment may have changed since the hours were entered, so they are checked again.</summary>
    public void Submit(DateTimeOffset now, Deployment deployment)
    {
        EnsureDraft();
        if (TotalHours == 0)
        {
            throw new DomainException("This week has no hours to send.");
        }

        EnsureStillFits(deployment);
        Status = TimesheetStatus.Submitted;
        SubmittedAt = now;
        DecidedAt = null;
        Version++;
    }

    /// <summary>The hours must still lie within a deployment that was not cancelled; it may have been cut short since.</summary>
    public void EnsureStillFits(Deployment deployment)
    {
        if (deployment.Status == DeploymentStatus.Cancelled)
        {
            throw new DomainException("The deployment was cancelled, so this week cannot be billed.");
        }

        for (var day = 0; day < 7; day++)
        {
            if (Hours[day] > 0 && !deployment.Period.Covers(WeekStart.AddDays(day)))
            {
                throw new DomainException(string.Create(
                    System.Globalization.CultureInfo.InvariantCulture, $"The deployment no longer covers {WeekStart.AddDays(day):d MMM}. Correct the hours first."));
            }
        }
    }

    /// <summary>Whether any hours are logged after <paramref name="day"/>, which a deployment ending then would leave unbilled.</summary>
    public bool HasHoursAfter(DateOnly day) => Enumerable.Range(0, 7).Any(d => Hours[d] > 0 && WeekStart.AddDays(d) > day);

    public void Approve(DateTimeOffset now)
    {
        EnsureSubmitted();
        // DecidedAt and the comment of an earlier rejection are replaced by this decision.
        Status = TimesheetStatus.Approved;
        DecidedAt = now;
        Version++;
    }

    public void Reject(string comment, DateTimeOffset now)
    {
        EnsureSubmitted();
        RejectionComment = Text.Required(comment, "comment");
        Status = TimesheetStatus.Rejected;
        DecidedAt = now;
        Version++;
    }

    /// <summary>A rejected timesheet goes back to Draft to be corrected; the client's comment stays for reference.</summary>
    public void Reopen()
    {
        if (Status != TimesheetStatus.Rejected)
        {
            throw new DomainException("Only a rejected timesheet can be reopened.");
        }

        Status = TimesheetStatus.Draft;
        Version++;
    }

    /// <summary>Approves a timesheet the client has left submitted for <paramref name="deemedApprovalDays"/> days or more.</summary>
    public bool DeemApproveIfDue(DateTimeOffset now, int deemedApprovalDays)
    {
        if (Status != TimesheetStatus.Submitted || SubmittedAt is not { } submitted || now < submitted.AddDays(deemedApprovalDays))
        {
            return false;
        }

        Approve(now);
        DeemedApproved = true;
        return true;
    }

    private void EnsureDraft()
    {
        if (Status != TimesheetStatus.Draft)
        {
            throw new DomainException($"This timesheet is {Status.ToString().ToLowerInvariant()}; only a draft can change.");
        }
    }

    private void EnsureSubmitted()
    {
        if (Status != TimesheetStatus.Submitted)
        {
            throw new DomainException($"This timesheet is {Status.ToString().ToLowerInvariant()}; only a submitted one can be approved or rejected.");
        }
    }
}
