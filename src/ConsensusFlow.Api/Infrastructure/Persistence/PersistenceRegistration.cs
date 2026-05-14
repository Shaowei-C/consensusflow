using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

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
                options.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
            }
        });

        return services;
    }

    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ConsensusFlowDbContext>();
        await db.Database.MigrateAsync();

        var seedEnabled = app.Configuration.GetValue<bool>("ConsensusFlow:SeedDemoData", defaultValue: true);
        if (seedEnabled)
        {
            await SeedDatabaseAsync(db);
        }
    }

    private static async Task SeedDatabaseAsync(ConsensusFlowDbContext db)
    {
        var templateId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        if (await db.FormTemplates.AnyAsync(x => x.Id == templateId)) return;

        var template = new ConsensusFlow.Api.Modules.Templates.FormTemplate
        {
            Id = templateId,
            Code = "DEMO-001",
            Name = "示範流程範本",
            Description = "這是一個自動生成的測試範本",
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        var version = new ConsensusFlow.Api.Modules.Templates.TemplateVersion
        {
            Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
            FormTemplateId = templateId,
            VersionNumber = 1,
            Status = ConsensusFlow.Api.Modules.Templates.TemplateVersionStatus.Published,
            Notes = "Initial Seed",
            WorkflowJson = "{}",
            OutputDefinitionJson = "{}",
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        db.FormTemplates.Add(template);
        db.TemplateVersions.Add(version);
        await db.SaveChangesAsync();
    }
}
