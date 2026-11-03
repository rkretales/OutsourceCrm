using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Features.Access;
using OutsourceCrm.Api.Features.Clients;
using OutsourceCrm.Api.Features.Contracts;
using OutsourceCrm.Api.Features.Invoicing;
using OutsourceCrm.Api.Features.Pipeline;
using OutsourceCrm.Api.Features.Recruitment;
using OutsourceCrm.Api.Features.Requests;
using OutsourceCrm.Api.Features.Staff;
using OutsourceCrm.Api.Features.Timesheets;
using OutsourceCrm.Api.Infrastructure;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Features.Demo;

/// <summary>
/// Creates the demo companies, their people and their clients. Safe to run repeatedly: each step
/// checks what already exists and adds only what is missing, so it runs on every <c>migrate</c> in demo mode.
/// </summary>
public sealed partial class DemoSeeder(
    CrmDbContext db, CompanyProvisioning provisioning, UserManager<AppUser> users, TimeProvider clock, ILogger<DemoSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct)
    {
        foreach (var company in DemoAccounts.Companies)
        {
            if (!await db.Companies.AnyAsync(c => c.Id == company.Id, ct))
            {
                await provisioning.CreateAsync(company.Name, company.TimeZoneId, company.Currency, company.Id, ct);
                LogSeeded(logger, company.Name);
            }
        }

        foreach (var account in DemoAccounts.Internal)
        {
            await EnsureUserAsync(account, () => AppUser.CreateInternal(account.Company.Id, account.Email, account.DisplayName), ct);
        }

        foreach (var company in DemoAccounts.Companies)
        {
            await SeedClientsAsync(company, ct);
            await SeedContractsAsync(company, ct);
            await SeedDealsAsync(company, ct);
        }

        await SeedRecruitmentAsync(DemoAccounts.HarborPine, ct);
        foreach (var company in DemoAccounts.Companies)
        {
            await SeedStaffAsync(company, ct);
            await SeedTimesheetsAsync(company, ct);
            await SeedInvoicesAsync(company, ct);
        }

        foreach (var account in DemoAccounts.Portal)
        {
            var clientId = await ClientIdAsync(account.Company, account.Client!, ct);
            await EnsureUserAsync(account, () => AppUser.CreatePortal(account.Company.Id, clientId, account.Email, account.DisplayName), ct);
        }

        // Requests come last: Brightwater's are raised by its portal user.
        await SeedRequestsAsync(DemoAccounts.HarborPine, ct);
    }

    private async Task SeedClientsAsync(DemoCompany company, CancellationToken ct)
    {
        using var _ = db.CompanyScope.Enter(company.Id);
        if (await db.Clients.AnyAsync(ct))
        {
            return;
        }

        var people = await db.CompanyUsers.ToDictionaryAsync(u => u.Email!, u => u.Id, StringComparer.OrdinalIgnoreCase, ct);
        foreach (var demo in DemoClients.All.Where(c => c.Company == company))
        {
            var client = Client.Create(demo.Name, demo.Status, people[demo.AccountManager], clock.GetUtcNow());
            client.Describe(demo.Industry, demo.Country, website: null);
            client.ReplaceTeam(demo.Team.Select(email => people[email]));
            db.Clients.Add(client);

            foreach (var person in demo.Contacts)
            {
                var contact = Contact.Create(client.Id, person.Name, person.Email, phone: null, person.JobTitle);
                contact.MarkPrimary(person.IsPrimary);
                db.Add(contact);
            }
        }

        await db.SaveChangesAsync(ct);
        LogSeededClients(logger, company.Name);
    }

    private async Task SeedContractsAsync(DemoCompany company, CancellationToken ct)
    {
        using var _ = db.CompanyScope.Enter(company.Id);
        if (await db.Contracts.AnyAsync(ct))
        {
            return;
        }

        var today = CompanyCalendar.Today(company.TimeZoneId, clock);
        var clients = await db.Clients.ToDictionaryAsync(c => c.Name, c => c.Id, ct);
        foreach (var demo in DemoContracts.All.Where(c => c.Company == company))
        {
            var start = new DateOnly(today.Year, today.Month, 1).AddMonths(-demo.StartedMonthsAgo);
            DateOnly? end = demo.EndsInDays is { } days ? today.AddDays(days) : null;
            var contract = Contract.Create(clients[demo.Client], start, end, demo.PaymentTermsDays, demo.Reference);
            contract.SetRenewal(demo.AutoRenew, termMonths: 12);
            foreach (var rate in demo.Rates)
            {
                contract.AddRateLine(rate.RoleTitle, rate.Model, rate.Rate, start, effectiveTo: null);
            }

            db.Contracts.Add(contract);
        }

        await db.SaveChangesAsync(ct);
        LogSeededContracts(logger, company.Name);
    }

    private async Task SeedDealsAsync(DemoCompany company, CancellationToken ct)
    {
        using var _ = db.CompanyScope.Enter(company.Id);
        if (await db.Deals.AnyAsync(d => d.Kind != DealKind.Renewal, ct))
        {
            return;
        }

        var today = CompanyCalendar.Today(company.TimeZoneId, clock);
        var clients = await db.Clients.ToDictionaryAsync(c => c.Name, c => c.Id, ct);
        var people = await db.CompanyUsers.ToDictionaryAsync(u => u.Email!, u => u.Id, StringComparer.OrdinalIgnoreCase, ct);
        foreach (var demo in DemoDeals.All.Where(d => d.Company == company))
        {
            var day = today.AddDays(demo.DaysFromToday);
            var deal = Deal.Open(clients[demo.Client], demo.Kind, demo.Title, people[demo.Owner], demo.Seats, demo.RoleTitle, demo.MonthlyRate, day);
            switch (demo.Stage)
            {
                case DealStage.Won:
                    deal.Win(day);
                    break;
                case DealStage.Lost:
                    deal.Lose(demo.LostReason!, day);
                    break;
                default:
                    deal.MoveTo(demo.Stage);
                    break;
            }

            db.Deals.Add(deal);
        }

        await db.SaveChangesAsync(ct);
        LogSeededDeals(logger, company.Name);
    }

    private async Task SeedRecruitmentAsync(DemoCompany company, CancellationToken ct)
    {
        using var _ = db.CompanyScope.Enter(company.Id);
        if (await db.Candidates.AnyAsync(ct))
        {
            return;
        }

        var now = clock.GetUtcNow();
        var today = CompanyCalendar.Today(company.TimeZoneId, clock);
        var candidates = DemoRecruitment.Candidates.ToDictionary(c => c.FullName, c => Candidate.Add(c.FullName, c.Email, phone: null, c.Headline, now));
        db.Candidates.AddRange(candidates.Values);

        var clients = await db.Clients.ToDictionaryAsync(c => c.Name, c => c.Id, ct);
        foreach (var demo in DemoRecruitment.Requests)
        {
            var clientId = clients[demo.Client];
            var rate = await RateCard.CurrentRateAsync(db, clientId, demo.RoleTitle, today, ct);
            var request = HeadcountRequest.Raise(clientId, demo.RoleTitle, demo.Positions, rate?.Id, dealId: null, now);
            db.HeadcountRequests.Add(request);
            foreach (var step in demo.Applications)
            {
                // A demo started long ago may have contracts that have since ended; skip the offer rather than fail to start.
                var reachable = request.Status == HeadcountRequestStatus.Open || step.Stage != ApplicationStage.Offer
                    ? step
                    : step with { Stage = ApplicationStage.ClientInterview };
                db.Applications.Add(Advance(Application.Start(request, candidates[step.Candidate].Id, now), request, reachable, now));
            }
        }

        await db.SaveChangesAsync(ct);
        LogSeededRecruitment(logger, company.Name);
    }

    /// <summary>
    /// Places demo staff in their seats from when each rate began (staggered by a few weeks so the history looks
    /// lived-in), and adds a bench: one person whose placement ended and one new hire not yet placed.
    /// </summary>
    private async Task SeedStaffAsync(DemoCompany company, CancellationToken ct)
    {
        using var _ = db.CompanyScope.Enter(company.Id);
        if (await db.StaffMembers.AnyAsync(ct))
        {
            return;
        }

        var today = CompanyCalendar.Today(company.TimeZoneId, clock);
        var clients = await db.Clients.ToDictionaryAsync(c => c.Name, c => c.Id, ct);
        // Each company draws names from its own range, so re-seeding one company never reuses another's names.
        var index = DemoAccounts.Companies.ToList().IndexOf(company) * 200;
        var yearAgo = today.AddMonths(-12);
        foreach (var seats in DemoStaff.Seats.Where(s => s.Company == company))
        {
            var rate = await RateCard.CurrentRateAsync(db, clients[seats.Client], seats.RoleTitle, today, ct);
            if (rate is null)
            {
                continue;
            }

            // The team grows over the year: people arrive spread across the first four fifths of it.
            var from = rate.EffectiveFrom > yearAgo ? rate.EffectiveFrom : yearAgo;
            var span = (today.DayNumber - from.DayNumber) * 4 / 5;
            for (var person = 0; person < seats.People; person++)
            {
                var start = from.AddDays(span * person / seats.People);
                var staff = PlaceDemoStaff(DemoStaff.NameFor(index), company, start, rate.Rate);
                var deployment = AddDeployment(staff, clients[seats.Client], rate.Id, start, today);

                // About one in nine leaves a few months in, and a replacement starts a week later: attrition in the history.
                if (index++ % 9 == 4 && start < today.AddMonths(-6))
                {
                    var lastDay = start.AddMonths(3 + (index % 3));
                    deployment.End(lastDay, index % 2 == 0 ? EndReason.Resigned : EndReason.Terminated, today);
                    var replacement = PlaceDemoStaff(DemoStaff.NameFor(index++), company, lastDay.AddDays(8), rate.Rate);
                    AddDeployment(replacement, clients[seats.Client], rate.Id, lastDay.AddDays(8), today);
                }
            }
        }

        if (company == DemoAccounts.HarborPine)
        {
            var kestrel = await RateCard.CurrentRateAsync(db, clients["Kestrel Retail Group"], "Customer Support Agent", today, ct);
            var ended = PlaceDemoStaff(DemoStaff.EndedPlacement, company, today.AddMonths(-8), kestrel!.Rate);
            AddDeployment(ended, clients["Kestrel Retail Group"], kestrel.Id, today.AddMonths(-8), today)
                .End(today.AddDays(-20), EndReason.ClientEnded, today);
            PlaceDemoStaff(DemoStaff.NewHire, company, today.AddDays(-10), 900m);
        }

        await db.SaveChangesAsync(ct);
        LogSeededStaff(logger, company.Name);
    }

    /// <summary>
    /// Eight weeks of timesheets for each hourly deployment: older weeks approved (every third one deemed approved),
    /// last week waiting for the client, and this week a draft. One week was rejected and corrected.
    /// </summary>
    private async Task SeedTimesheetsAsync(DemoCompany company, CancellationToken ct)
    {
        using var _ = db.CompanyScope.Enter(company.Id);
        if (await db.Timesheets.AnyAsync(ct))
        {
            return;
        }

        var today = CompanyCalendar.Today(company.TimeZoneId, clock);
        var thisMonday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var hourly = await db.Deployments
            .Where(Deployment.Current)
            .Join(db.Set<RateLine>(), d => d.RateLineId, l => l.Id, (d, l) => new { Deployment = d, l.BillingModel })
            .Where(x => x.BillingModel == BillingModel.Hourly)
            .Select(x => x.Deployment)
            .ToListAsync(ct);

        var week = 0;
        foreach (var deployment in hourly)
        {
            var period = deployment.Period;
            for (var monday = thisMonday.AddDays(-7 * 8); monday <= thisMonday; monday = monday.AddDays(7), week++)
            {
                if (!Enumerable.Range(0, 7).Any(d => period.Covers(monday.AddDays(d))))
                {
                    continue;
                }

                var timesheet = Timesheet.Start(deployment.Id, deployment.ClientId, monday, period, today);
                var weekday = week % 3 == 0 ? 7.5m : 8m;
                timesheet.SetHours(
                    [.. Enumerable.Range(0, 7).Select(d => d < 5 && period.Covers(monday.AddDays(d)) && monday.AddDays(d) <= today ? weekday : 0m)],
                    period, today);
                db.Timesheets.Add(timesheet);
                if (monday == thisMonday)
                {
                    continue;
                }

                // Sent first thing on the Monday after; never later than now, whatever the company's time zone.
                var submitted = Earlier(new DateTimeOffset(monday.AddDays(7).ToDateTime(new TimeOnly(1, 0)), TimeSpan.Zero), clock.GetUtcNow());
                timesheet.Submit(submitted, deployment);
                if (monday == thisMonday.AddDays(-7))
                {
                    continue;
                }

                if (monday == thisMonday.AddDays(-28))
                {
                    // The client spotted a public holiday; the week was corrected and sent again.
                    timesheet.Reject("Thursday was a public holiday", submitted.AddHours(5));
                    timesheet.Reopen();
                    timesheet.SetHours([.. timesheet.Hours.Select((h, d) => d == 3 ? 0m : h)], period, today);
                    timesheet.Submit(submitted.AddDays(1), deployment);
                    timesheet.Approve(submitted.AddDays(2));
                }
                else if (week % 3 == 0)
                {
                    timesheet.DeemApproveIfDue(submitted.AddDays(7), deemedApprovalDays: 7);
                }
                else
                {
                    timesheet.Approve(submitted.AddDays(1));
                }
            }
        }

        await db.SaveChangesAsync(ct);
        LogSeededTimesheets(logger, company.Name);
    }

    /// <summary>
    /// Runs the last twelve months through the real invoice run: older months issued and paid (one client slow to pay),
    /// the month before last issued and awaiting payment, and last month left as drafts to review and issue.
    /// </summary>
    private async Task SeedInvoicesAsync(DemoCompany company, CancellationToken ct)
    {
        using var _ = db.CompanyScope.Enter(company.Id);
        if (await db.Invoices.AnyAsync(ct))
        {
            return;
        }

        var today = CompanyCalendar.Today(company.TimeZoneId, clock);
        var thisMonth = BillingMonth.Of(today);
        // One client has an invoice from four months ago still unpaid, well overdue: its health shows it.
        var slowPayer = await db.Clients.Where(c => c.Name == "Kestrel Retail Group").Select(c => (Guid?)c.Id).SingleOrDefaultAsync(ct);
        for (var monthsAgo = 12; monthsAgo >= 1; monthsAgo--)
        {
            var month = BillingMonth.Of(thisMonth.First.AddMonths(-monthsAgo));
            var run = await InvoiceRun.RunAsync(db, month, ct);
            if (monthsAgo == 1)
            {
                continue;
            }

            var issuedOn = month.Last.AddDays(3);
            var drafts = await db.Invoices.Where(i => run.Drafts.Contains(i.Id)).ToListAsync(ct);
            var terms = await db.Contracts.Where(c => drafts.Select(d => d.ContractId).Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.PaymentTermsDays, ct);
            foreach (var invoice in drafts.OrderBy(i => i.Id))
            {
                invoice.Issue(await InvoiceNumbers.NextAsync(db, company.Id, issuedOn.Year, ct), issuedOn, terms[invoice.ContractId]);
                var unpaid = monthsAgo <= 2 || (monthsAgo == 4 && invoice.ClientId == slowPayer);
                if (!unpaid)
                {
                    invoice.MarkPaid(issuedOn.AddDays(12 + (monthsAgo % 4) * 5), today);
                }
            }

            await db.SaveChangesAsync(ct);
        }

        LogSeededInvoices(logger, company.Name);
    }

    /// <summary>Replays each demo request's story from when it was raised, so its SLA clocks read as they would have.</summary>
    private async Task SeedRequestsAsync(DemoCompany company, CancellationToken ct)
    {
        using var _ = db.CompanyScope.Enter(company.Id);
        if (await db.Requests.AnyAsync(ct))
        {
            return;
        }

        var now = clock.GetUtcNow();
        var clients = await db.Clients.ToDictionaryAsync(c => c.Name, c => c.Id, ct);
        var people = await db.CompanyUsers.ToDictionaryAsync(u => u.Email!, u => u.Id, StringComparer.OrdinalIgnoreCase, ct);
        var support = new MessageAuthor(people["support@harborpine.demo"], FromCompany: true);
        var rosa = new MessageAuthor(people["rosa.field@brightwater.demo"], FromCompany: false);
        foreach (var demo in DemoRequests.All)
        {
            var raised = now.AddHours(-demo.HoursAgo);
            var author = demo.Client == DemoClients.Brightwater ? rosa : new MessageAuthor(people["accounts@harborpine.demo"], FromCompany: true);
            var request = ClientRequest.Raise(clients[demo.Client], demo.Title, demo.Category, demo.Priority, demo.Body, author, raised);
            foreach (var step in demo.Steps)
            {
                var at = raised.AddHours(step.AfterHours);
                switch (step)
                {
                    case Reply reply:
                        request.AddMessage(support, reply.Body, reply.Internal, at);
                        break;
                    case ClientReply reply:
                        request.AddMessage(rosa, reply.Body, isInternalNote: false, at);
                        break;
                    case Move move:
                        request.MoveTo(move.Status, at);
                        break;
                }
            }

            request.Assign(support.UserId);
            db.Requests.Add(request);
        }

        await db.SaveChangesAsync(ct);
        LogSeededRequests(logger, company.Name);
    }

    private static DateTimeOffset Earlier(DateTimeOffset a, DateTimeOffset b) => a < b ? a : b;

    private StaffMember PlaceDemoStaff(string name, DemoCompany company, DateOnly hiredOn, decimal billedRate)
    {
        var domain = company == DemoAccounts.HarborPine ? "harborpine.demo" : "meridiantalent.demo";
        var email = $"{name.ToLowerInvariant().Replace(' ', '.')}@{domain}";
        var staff = StaffMember.Add(name, email, phone: null, hiredOn, decimal.Round(billedRate * DemoStaff.CostShare, 0));
        db.StaffMembers.Add(staff);
        return staff;
    }

    /// <summary>A deployment as if it had been planned before it started, then brought up to date with today.</summary>
    private Deployment AddDeployment(StaffMember staff, Guid clientId, Guid rateLineId, DateOnly start, DateOnly today)
    {
        var deployment = Deployment.Plan(staff.Id, clientId, rateLineId, start, today: start);
        deployment.CatchUp(today);
        db.Deployments.Add(deployment);
        return deployment;
    }

    /// <summary>Takes a new application to its demo stage through the same rules a recruiter follows.</summary>
    private static Application Advance(Application application, HeadcountRequest request, DemoApplication step, DateTimeOffset now)
    {
        if (step.Stage == ApplicationStage.Rejected)
        {
            application.Reject(step.Reason!, now);
            return application;
        }

        var target = step.Stage == ApplicationStage.Offer ? ApplicationStage.ClientInterview : step.Stage;
        if (target != ApplicationStage.Sourced)
        {
            application.MoveTo(target, request, now);
        }

        if (step.ClientApproved)
        {
            application.ApproveByClient(now);
        }

        if (step.Stage == ApplicationStage.Offer)
        {
            application.MoveTo(ApplicationStage.Offer, request, now);
        }

        return application;
    }

    private async Task<Guid> ClientIdAsync(DemoCompany company, string clientName, CancellationToken ct)
    {
        using var _ = db.CompanyScope.Enter(company.Id);
        return await db.Clients.Where(c => c.Name == clientName).Select(c => c.Id).SingleAsync(ct);
    }

    private async Task EnsureUserAsync(DemoAccount account, Func<AppUser> create, CancellationToken ct)
    {
        if (await users.FindByEmailAsync(account.Email) is not null)
        {
            return;
        }

        var user = create();
        var created = await users.CreateAsync(user, DemoAccounts.Password);
        if (!created.Succeeded)
        {
            throw new InvalidOperationException($"Could not seed {account.Email}: {string.Join(" ", created.Errors.Select(e => e.Description))}");
        }

        using (db.CompanyScope.Enter(account.Company.Id))
        {
            var role = await db.Roles.SingleAsync(r => r.Name == account.Role, ct);
            db.UserRoles.Add(UserRole.Assign(user.Id, role));
            await db.SaveChangesAsync(ct);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded demo data: {What}")]
    private static partial void LogSeeded(ILogger logger, string what);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded demo clients for {Company}")]
    private static partial void LogSeededClients(ILogger logger, string company);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded demo requests for {Company}")]
    private static partial void LogSeededRequests(ILogger logger, string company);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded demo invoices for {Company}")]
    private static partial void LogSeededInvoices(ILogger logger, string company);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded demo timesheets for {Company}")]
    private static partial void LogSeededTimesheets(ILogger logger, string company);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded demo staff for {Company}")]
    private static partial void LogSeededStaff(ILogger logger, string company);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded demo recruitment for {Company}")]
    private static partial void LogSeededRecruitment(ILogger logger, string company);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded demo deals for {Company}")]
    private static partial void LogSeededDeals(ILogger logger, string company);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded demo contracts for {Company}")]
    private static partial void LogSeededContracts(ILogger logger, string company);
}
