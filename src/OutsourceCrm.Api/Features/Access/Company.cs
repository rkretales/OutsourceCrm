namespace OutsourceCrm.Api.Features.Access;

/// <summary>An outsourcing business using the system; the unit of data isolation (ADR 0001).</summary>
public sealed class Company
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";

    /// <summary>IANA time zone; calendar periods (invoice months, timesheet weeks) are computed in it.</summary>
    public string TimeZoneId { get; private set; } = "UTC";

    /// <summary>ISO 4217 code. Every amount in the company uses it (ADR 0005).</summary>
    public string Currency { get; private set; } = "USD";

    public decimal TaxRatePercent { get; private set; }
    public int DeemedApprovalDays { get; private set; } = 7;

    private Company() { }

    public static Company Create(string name, string timeZoneId, string currency = "USD", Guid? id = null) => new()
    {
        Id = id ?? Guid.CreateVersion7(),
        Name = name,
        TimeZoneId = timeZoneId,
        Currency = currency,
    };
}
