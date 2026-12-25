using System.Text.Json.Serialization;
using BasicCrm.Host.Api;
using BasicCrm.Host.Assistant;
using BasicCrm.Host.Backups;
using BasicCrm.Host.Desktop;
using BasicCrm.Host.Mcp;
using BasicCrm.Host.Security;
using BasicCrm.Infrastructure;
using BasicCrm.Service;
using BasicCrm.Service.ChatParsing;

var isScheduledBackup = ScheduledBackupRun.IsRequested(args);
var builder = WebApplication.CreateBuilder(ScheduledBackupRun.WithoutArgument(args));
builder.Configuration.AddEmbeddedDefaults();
var appUrl = builder.Configuration["Urls"]!.Split(';')[0];

if (isScheduledBackup)
{
    if (!SingleInstance.IsRunning()) await ScheduledBackupRun.RunAsync(builder);
    return;
}

using var singleInstance = SingleInstance.Acquire();
if (!singleInstance.IsOwner)
{
    Browser.Open(appUrl);
    return;
}

// Em desenvolvimento o programa roda no terminal; fora dele, é o executável aberto pelo atalho.
var runsAsDesktopApp = !builder.Environment.IsDevelopment();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddServices();
builder.Services.AddHostedService<BackupScheduler>();
builder.Services.AddCrmMcpServer();
builder.Services.AddAssistant(builder.Configuration);
if (runsAsDesktopApp)
    builder.Services.AddHostedService(provider => new TrayIcon(provider.GetRequiredService<IHostApplicationLifetime>(), appUrl));

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ServiceExceptionHandler>();

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<ParserProfileService>().EnsureDefaultsAsync();
}

app.Environment.UseEmbeddedWebRootWhenMissing();
app.UseExceptionHandler();
app.Use((context, next) =>
{
    // Segunda barreira para o chat: nenhuma imagem de fora carrega na tela, nem se o front deixasse passar.
    context.Response.Headers.ContentSecurityPolicy = "img-src 'self' data:";
    return next(context);
});
app.UseMiddleware<ApiAccessGuard>();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api");
api.MapHealthEndpoints();
api.MapProjectEndpoints();
api.MapStageEndpoints();
api.MapCustomFieldEndpoints();
api.MapContactEndpoints();
api.MapInteractionEndpoints();
api.MapSettingsEndpoints();
api.MapParserProfileEndpoints();
api.MapBackupEndpoints();
api.MapApiKeyEndpoints();
api.MapAssistantEndpoints();
api.MapFallback(() => Results.NotFound());

app.MapMcp("/mcp");

// Clientes MCP procuram metadados de OAuth aqui; sem isto receberiam o index.html do front.
app.Map("/.well-known/{**path}", () => Results.NotFound());

app.MapFallbackToFile("index.html");

if (runsAsDesktopApp) app.Lifetime.ApplicationStarted.Register(() => Browser.Open(appUrl));

try
{
    await app.RunAsync();
}
catch (IOException exception) when (runsAsDesktopApp)
{
    System.Windows.Forms.MessageBox.Show(
        $"Não foi possível abrir o Basic CRM em {appUrl}. Outro programa pode estar usando a porta.\n\n{exception.Message}",
        "Basic CRM", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
}
