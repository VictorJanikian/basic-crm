using BasicCrm.Host.Api;
using BasicCrm.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

await app.Services.InitializeDatabaseAsync();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGroup("/api").MapHealthEndpoints();

app.MapFallbackToFile("index.html");

app.Run();
