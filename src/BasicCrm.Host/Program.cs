using System.Text.Json.Serialization;
using BasicCrm.Host.Api;
using BasicCrm.Host.Backups;
using BasicCrm.Host.Mcp;
using BasicCrm.Host.Security;
using BasicCrm.Infrastructure;
using BasicCrm.Service;
using BasicCrm.Service.ChatParsing;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddServices();
builder.Services.AddHostedService<BackupScheduler>();
builder.Services.AddCrmMcpServer();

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

app.UseExceptionHandler();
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
api.MapFallback(() => Results.NotFound());

app.MapMcp("/mcp");

// Clientes MCP procuram metadados de OAuth aqui; sem isto receberiam o index.html do front.
app.Map("/.well-known/{**path}", () => Results.NotFound());

app.MapFallbackToFile("index.html");

app.Run();
