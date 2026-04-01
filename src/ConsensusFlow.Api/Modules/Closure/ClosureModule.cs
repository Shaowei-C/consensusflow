using ConsensusFlow.Api.Infrastructure.Persistence;
using ConsensusFlow.Api.Modules.AI;
using ConsensusFlow.Api.Modules.Audit;
using ConsensusFlow.Api.Modules.Cases;
using ConsensusFlow.Api.Modules.Integrations;
using Microsoft.EntityFrameworkCore;

namespace ConsensusFlow.Api.Modules.Closure;

public enum WriteBackStatus
{
    Pending,
    Succeeded,
    Failed
}

public sealed class FinalOutputDraft
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string TopicConclusionsJson { get; set; } = "[]";
    public string Risks { get; set; } = string.Empty;
    public string TargetSystem { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;
    public string StructuredPayloadJson { get; set; } = "{}";
    public bool IsApproved { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTimeOffset GeneratedAtUtc { get; set; }
    public DateTimeOffset? ReviewedAtUtc { get; set; }
    public ConsensusCase? ConsensusCase { get; set; }
}

public sealed class WriteBackRecord
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public string TargetSystem { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;
    public string RequestPayloadJson { get; set; } = "{}";
    public string? ResponsePayloadJson { get; set; }
    public WriteBackStatus Status { get; set; }
    public string? CorrelationId { get; set; }
    public DateTimeOffset RequestedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public ConsensusCase? ConsensusCase { get; set; }
}

public sealed record GenerateFinalOutputRequest(string RequestedBy, string TargetSystem);
public sealed record ApproveFinalOutputRequest(string ReviewedBy);
public sealed record FinalizeAndWriteBackRequest(string RequestedBy);
public sealed record CloseCaseRequest(string RequestedBy);

public sealed record WriteBackRecordContract(Guid Id, string TargetSystem, string DocumentNumber, WriteBackStatus Status, string? CorrelationId, DateTimeOffset RequestedAtUtc, DateTimeOffset? CompletedAtUtc);
public sealed record FinalOutputDraftContract(Guid Id, Guid CaseId, string Summary, string TopicConclusionsJson, string Risks, string TargetSystem, string DocumentNumber, string StructuredPayloadJson, bool IsApproved, string? ReviewedBy, DateTimeOffset GeneratedAtUtc, DateTimeOffset? ReviewedAtUtc);

public static class ClosureModule
{
    public static IServiceCollection AddClosureModule(this IServiceCollection services) => services;

    public static IEndpointRouteBuilder MapClosureEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cases/{caseId:guid}").WithTags("Closure");

        // POST /api/cases/{id}/finalize — 生成最終輸出草稿
        group.MapPost("/finalize", async (Guid caseId, GenerateFinalOutputRequest request, ConsensusFlowDbContext db, IAiService aiService, CancellationToken cancellationToken) =>
        {
            var entity = await db.Cases
                .Include(x => x.Topics)
                .Include(x => x.FinalOutputDrafts)
                .FirstOrDefaultAsync(x => x.Id == caseId, cancellationToken);

            if (entity is null)
            {
                return Results.NotFound();
            }

            if (entity.Status != CaseStatus.ReadyToClose && entity.Status != CaseStatus.PendingConfirmation)
            {
                return Results.BadRequest(new { message = "案件尚未就緒，無法生成最終輸出。" });
            }

            var conclusions = entity.Topics
                .OrderBy(t => t.SortOrder)
                .Select(t => new { t.Code, t.Name, t.Status, t.LastSummary, t.ConfirmedBy })
                .ToList();

            var summary = await aiService.SummarizeCaseAsync(entity, cancellationToken);

            var draft = new FinalOutputDraft
            {
                Id = Guid.NewGuid(),
                CaseId = caseId,
                Summary = summary,
                TopicConclusionsJson = System.Text.Json.JsonSerializer.Serialize(conclusions),
                Risks = entity.Topics.Any(t => t.Status == CaseTopicStatus.Blocked) ? "有阻擋議題未解決，請確認後再結案。" : string.Empty,
                TargetSystem = request.TargetSystem.Trim(),
                DocumentNumber = $"{entity.CaseNumber}-OUTPUT",
                StructuredPayloadJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    caseNumber = entity.CaseNumber,
                    title = entity.Title,
                    targetSystem = request.TargetSystem,
                    conclusions
                }),
                IsApproved = false,
                GeneratedAtUtc = DateTimeOffset.UtcNow
            };

            entity.FinalOutputDrafts.Add(draft);
            db.AddCaseAudit(caseId, "case.finalize.drafted", AuditActorType.System, request.RequestedBy, $"生成最終輸出草稿 {draft.DocumentNumber}");
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/api/cases/{caseId}/finalize", MapDraftContract(draft));
        });

        // GET /api/cases/{id}/finalize — 取得最新草稿
        group.MapGet("/finalize", async (Guid caseId, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var draft = await db.FinalOutputDrafts
                .Where(x => x.CaseId == caseId)
                .OrderByDescending(x => x.GeneratedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            return draft is null ? Results.NotFound() : Results.Ok(MapDraftContract(draft));
        });

        // POST /api/cases/{id}/close — 寫回並結案
        group.MapPost("/close", async (Guid caseId, CloseCaseRequest request, ConsensusFlowDbContext db, IWriteBackService writeBackService, CancellationToken cancellationToken) =>
        {
            var entity = await db.Cases
                .Include(x => x.FinalOutputDrafts)
                .Include(x => x.WriteBackRecords)
                .FirstOrDefaultAsync(x => x.Id == caseId, cancellationToken);

            if (entity is null)
            {
                return Results.NotFound();
            }

            if (entity.Status is CaseStatus.Closed or CaseStatus.Archived)
            {
                return Results.BadRequest(new { message = "案件已結案。" });
            }

            var draft = entity.FinalOutputDrafts.OrderByDescending(d => d.GeneratedAtUtc).FirstOrDefault();

            var writeBackRecord = new WriteBackRecord
            {
                Id = Guid.NewGuid(),
                CaseId = caseId,
                TargetSystem = draft?.TargetSystem ?? "ERP",
                DocumentNumber = draft?.DocumentNumber ?? $"{entity.CaseNumber}-CLOSE",
                RequestPayloadJson = draft?.StructuredPayloadJson ?? "{}",
                CorrelationId = Guid.NewGuid().ToString("N"),
                Status = WriteBackStatus.Pending,
                RequestedAtUtc = DateTimeOffset.UtcNow
            };

            // 呼叫 mock write-back service
            await writeBackService.WriteResultAsync(entity.CaseNumber, writeBackRecord.RequestPayloadJson, cancellationToken);

            writeBackRecord.Status = WriteBackStatus.Succeeded;
            writeBackRecord.CompletedAtUtc = DateTimeOffset.UtcNow;
            writeBackRecord.ResponsePayloadJson = """{"status":"accepted"}""";

            entity.WriteBackRecords.Add(writeBackRecord);
            entity.Status = CaseStatus.Closed;
            entity.ClosedAtUtc = DateTimeOffset.UtcNow;

            db.AddCaseAudit(caseId, "case.closed", AuditActorType.User, request.RequestedBy, $"案件 {entity.CaseNumber} 已結案，寫回記錄 {writeBackRecord.CorrelationId}");
            await db.SaveChangesAsync(cancellationToken);

            return Results.Ok(new WriteBackRecordContract(writeBackRecord.Id, writeBackRecord.TargetSystem, writeBackRecord.DocumentNumber, writeBackRecord.Status, writeBackRecord.CorrelationId, writeBackRecord.RequestedAtUtc, writeBackRecord.CompletedAtUtc));
        });

        return app;
    }

    private static FinalOutputDraftContract MapDraftContract(FinalOutputDraft d) => new(
        d.Id, d.CaseId, d.Summary, d.TopicConclusionsJson, d.Risks, d.TargetSystem, d.DocumentNumber, d.StructuredPayloadJson, d.IsApproved, d.ReviewedBy, d.GeneratedAtUtc, d.ReviewedAtUtc);
}
