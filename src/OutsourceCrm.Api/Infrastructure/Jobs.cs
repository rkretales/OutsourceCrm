using Microsoft.Extensions.Options;

namespace OutsourceCrm.Api.Infrastructure;

public sealed class JobOptions
{
    public const string Section = "Jobs";

    /// <summary>Scheduled background jobs run when true. Off in tests, which run jobs directly with a fake clock.</summary>
    public bool Enabled { get; set; } = true;
}

/// <summary>
/// Work that catches up with the calendar: it runs at start-up and then every hour, and a run that finds
/// nothing to do does nothing. Each run gets its own DI scope. Jobs run in the order they are registered.
/// </summary>
public interface IHourlyJob
{
    Task RunAsync(CancellationToken ct);
}

internal sealed partial class HourlyJobs(
    IServiceScopeFactory scopes, TimeProvider clock, IOptions<JobOptions> options, ILogger<HourlyJobs> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), clock);
        do
        {
            await using var scope = scopes.CreateAsyncScope();
            foreach (var job in scope.ServiceProvider.GetServices<IHourlyJob>())
            {
                try
                {
                    await job.RunAsync(stoppingToken);
                }
                catch (Exception error) when (error is not OperationCanceledException)
                {
                    // The next run tries again; one failing job must not stop the others.
                    LogFailed(job.GetType().Name, error);
                }
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Hourly job {Job} failed")]
    private partial void LogFailed(string job, Exception error);
}
