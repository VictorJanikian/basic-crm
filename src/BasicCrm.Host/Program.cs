using BasicCrm.Host.Api;

var builder = WebApplication.CreateBuilder(args);

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGroup("/api").MapHealthEndpoints();

app.MapFallbackToFile("index.html");

app.Run();
