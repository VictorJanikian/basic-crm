using BasicCrm.Service.Agents;
using BasicCrm.Service.ApiKeys;
using BasicCrm.Service.Backups;
using BasicCrm.Service.ChatParsing;
using BasicCrm.Service.Contacts;
using BasicCrm.Service.CustomFields;
using BasicCrm.Service.Interactions;
using BasicCrm.Service.Projects;
using BasicCrm.Service.Settings;
using BasicCrm.Service.Stages;
using Microsoft.Extensions.DependencyInjection;

namespace BasicCrm.Service;

public static class DependencyInjection
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<ProjectService>();
        services.AddScoped<StageService>();
        services.AddScoped<CustomFieldService>();
        services.AddScoped<ContactService>();
        services.AddScoped<ParserProfileService>();
        services.AddScoped<InteractionService>();
        services.AddScoped<SettingsService>();
        services.AddScoped<BackupService>();
        services.AddScoped<ApiKeyService>();
        services.AddScoped<AgentService>();
        services.AddSingleton<BackupGate>();
        return services;
    }
}
