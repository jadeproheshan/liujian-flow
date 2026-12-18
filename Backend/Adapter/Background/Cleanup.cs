namespace Flow;

public class Cleanup(IServiceScopeFactory scopes) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromDays(1));
        do
        {
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IDiagramRepository>().Clean(DateTime.UtcNow.AddDays(-30));
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
