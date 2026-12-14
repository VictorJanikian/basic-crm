using BasicCrm.Infrastructure.Persistence;
using BasicCrm.Service.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BasicCrm.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var databaseOptions = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new DatabaseOptions();
        services.AddSingleton(databaseOptions);

        services.AddDbContext<CrmDbContext>(options => options.UseSqlite(databaseOptions.ConnectionString));
        services.AddScoped<ICrmDbContext>(provider => provider.GetRequiredService<CrmDbContext>());
        services.AddSingleton<IClock, SystemClock>();

        return services;
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        var databaseOptions = services.GetRequiredService<DatabaseOptions>();
        Directory.CreateDirectory(Path.GetDirectoryName(databaseOptions.Path)!);

        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}
