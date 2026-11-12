using LunchDeliveryManagement.Api.Data;
using LunchDeliveryManagement.Api.Data.Repositories;
using LunchDeliveryManagement.Api.Data.Repositories.Interface;
using LunchDeliveryManagement.Api.Services;
using LunchDeliveryManagement.Api.Services.Interface;
using Microsoft.EntityFrameworkCore;

namespace LunchDeliveryManagement.Api.Configuration;

public static class DependencyInjectionConfig
{
    public static IServiceCollection ResolveDependencies(this WebApplicationBuilder builder)
    {
        ConfigureDatabase(builder);
        InjectRepositories(builder);
        InjectServices(builder);

        return builder.Services;
    }

    private static void ConfigureDatabase(WebApplicationBuilder builder)
    {
        // Not versioned: comes from User Secrets in Development or from the
        // ConnectionStrings__DefaultConnection environment variable elsewhere.
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured. " +
                "Set it with 'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<value>\"' " +
                "or the ConnectionStrings__DefaultConnection environment variable.");

        builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(connectionString));
    }

    private static void InjectRepositories(WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
    }

    private static void InjectServices(WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
    }
}
