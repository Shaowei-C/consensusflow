using Microsoft.EntityFrameworkCore;

namespace ConsensusFlow.Api.Infrastructure.Persistence;

public static class PersistenceRegistration
{
    public static IServiceCollection AddConsensusFlowPersistence(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? configuration.GetConnectionString("ConsensusFlow")
            ?? throw new InvalidOperationException("Missing connection string 'Postgres' or 'ConsensusFlow'.");

        services.AddDbContext<ConsensusFlowDbContext>(options =>
        {
            options.UseNpgsql(connectionString);

            if (environment.IsDevelopment())
            {
                options.EnableDetailedErrors();
                options.EnableSensitiveDataLogging();
            }
        });

        return services;
    }

    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ConsensusFlowDbContext>();
        await db.Database.MigrateAsync();
    }
}
