using BasicCrm.Service.Backups;

namespace BasicCrm.Host.Backups;

public class BackupScheduler(IServiceScopeFactory scopeFactory, ILogger<BackupScheduler> logger) : BackgroundService
{
    private static readonly TimeSpan FirstCheckDelay = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(FirstCheckDelay, stoppingToken);
            using var timer = new PeriodicTimer(CheckInterval);
            do
            {
                await RunIfDueAsync(stoppingToken);
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task RunIfDueAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var run = await scope.ServiceProvider.GetRequiredService<BackupService>().RunIfDueAsync(stoppingToken);
            if (run is null) return;

            if (run.Succeeded) logger.LogInformation("Backup automático {FileName} concluído.", run.FileName);
            else logger.LogWarning("Backup automático com problemas: {Error} {@Results}", run.Error, run.Results);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Falha ao verificar o backup automático.");
        }
    }
}
