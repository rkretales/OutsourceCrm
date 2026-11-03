namespace OutsourceCrm.Api.Infrastructure;

public sealed class JobOptions
{
    public const string Section = "Jobs";

    /// <summary>Scheduled background jobs run when true. Off in tests, which run jobs directly with a fake clock.</summary>
    public bool Enabled { get; set; } = true;
}
