using BasicCrm.Service.Projects;
using BasicCrm.Service.Stages;
using Microsoft.Extensions.DependencyInjection;

namespace BasicCrm.Service;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<ProjectService>();
        services.AddScoped<StageService>();
        return services;
    }
}
