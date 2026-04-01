using System.Text.Json;
using ConsensusFlow.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ConsensusFlow.Api.Modules.Audit;

public enum AuditActorType
{
    User,
    System,
    AI,
    Integration
}

public sealed class AuditEntry
{
    public Guid Id { get; set; }
    public Guid? CaseId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public AuditActorType ActorType { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? PayloadJson { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; }
}

public sealed record AuditEntryResponse(
    Guid Id,
    Guid? CaseId,
    string EventType,
    AuditActorType ActorType,
    string ActorName,
    string Description,
    DateTimeOffset OccurredAtUtc,
    string? PayloadJson);

public static class AuditLogExtensions
{
    public static void AddCaseAudit(
        this ConsensusFlowDbContext db,
        Guid? caseId,
        string eventType,
        AuditActorType actorType,
        string actorName,
        string description,
        object? payload = null)
    {
        db.AuditEntries.Add(new AuditEntry
        {
            Id = Guid.NewGuid(),
            CaseId = caseId,
            EventType = eventType,
            ActorType = actorType,
            ActorName = actorName,
            Description = description,
            PayloadJson = payload is null ? null : JsonSerializer.Serialize(payload),
            OccurredAtUtc = DateTimeOffset.UtcNow
        });
    }
}

public static class AuditModule
{
    public static IServiceCollection AddAuditModule(this IServiceCollection services) => services;

    public static IEndpointRouteBuilder MapAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cases/{caseId:guid}/audit").WithTags("Audit");

        group.MapGet("/", async (Guid caseId, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var exists = await db.Cases.AnyAsync(x => x.Id == caseId, cancellationToken);
            if (!exists)
            {
                return Results.NotFound();
            }

            var items = await db.AuditEntries
                .Where(x => x.CaseId == caseId)
                .OrderByDescending(x => x.OccurredAtUtc)
                .Select(x => new AuditEntryResponse(
                    x.Id,
                    x.CaseId,
                    x.EventType,
                    x.ActorType,
                    x.ActorName,
                    x.Description,
                    x.OccurredAtUtc,
                    x.PayloadJson))
                .ToListAsync(cancellationToken);

            return Results.Ok(items);
        });

        return app;
    }
}
