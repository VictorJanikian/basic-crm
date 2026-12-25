using BasicCrm.Infrastructure;
using BasicCrm.Service;
using BasicCrm.Service.Backups;

namespace BasicCrm.Host.Backups;

/// <summary>
/// Execução sem tela, chamada pela tarefa agendada do Windows para que o backup aconteça mesmo com o
/// programa fechado. A agenda (intervalo, se está ligado) continua sendo a da tela de Configurações.
/// </summary>
public static class ScheduledBackupRun
{
    public const string Argument = "--backup";

    public static bool IsRequested(string[] args) => args.Contains(Argument, StringComparer.OrdinalIgnoreCase);

    public static string[] WithoutArgument(string[] args) =>
        args.Where(arg => !arg.Equals(Argument, StringComparison.OrdinalIgnoreCase)).ToArray();

    public static async Task RunAsync(WebApplicationBuilder builder)
    {
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddServices();

        await using var app = builder.Build();
        await app.Services.InitializeDatabaseAsync();

        await using var scope = app.Services.CreateAsyncScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<BackupService>>();
        var run = await scope.ServiceProvider.GetRequiredService<BackupService>().RunIfDueAsync();

        if (run is null) logger.LogInformation("Backup agendado: ainda não é hora.");
        else if (run.Succeeded) logger.LogInformation("Backup agendado {FileName} concluído.", run.FileName);
        else logger.LogWarning("Backup agendado com problemas: {Error}", run.Error);
    }
}
