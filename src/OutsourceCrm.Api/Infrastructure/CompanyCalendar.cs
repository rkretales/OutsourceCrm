using Microsoft.EntityFrameworkCore;
using OutsourceCrm.Api.Infrastructure.Persistence;

namespace OutsourceCrm.Api.Infrastructure;

/// <summary>
/// Today's date as the current company sees it. Contract status, renewal windows and invoice months
/// follow the company's time zone, not the server's.
/// </summary>
public sealed class CompanyCalendar(CrmDbContext db, TimeProvider clock)
{
    private TimeZoneInfo? _zone;

    public async Task<DateOnly> TodayAsync(CancellationToken ct)
    {
        _zone ??= await TimeZoneAsync(db, ct);
        return Today(_zone, clock);
    }

    /// <summary>The current company's time zone.</summary>
    public static async Task<TimeZoneInfo> TimeZoneAsync(CrmDbContext db, CancellationToken ct) =>
        TimeZoneInfo.FindSystemTimeZoneById(
            await db.Companies.Where(c => c.Id == db.CompanyScope.CompanyId).Select(c => c.TimeZoneId).SingleAsync(ct));

    /// <summary>Today's date in a company's time zone, for code that works across companies.</summary>
    public static DateOnly Today(string timeZoneId, TimeProvider clock) => Today(TimeZoneInfo.FindSystemTimeZoneById(timeZoneId), clock);

    /// <summary>Today's date in <paramref name="zone"/>.</summary>
    public static DateOnly Today(TimeZoneInfo zone, TimeProvider clock) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone).DateTime);
}
