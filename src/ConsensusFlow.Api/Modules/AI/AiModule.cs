using ConsensusFlow.Api.Infrastructure.Persistence;
using ConsensusFlow.Api.Modules.Audit;
using ConsensusFlow.Api.Modules.Cases;
using Microsoft.EntityFrameworkCore;

namespace ConsensusFlow.Api.Modules.AI;

public sealed class AiEvaluation
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public string RequestedBy { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public decimal ReadinessScore { get; set; }
    public bool IsReadyToClose { get; set; }
    public DateTimeOffset ExecutedAtUtc { get; set; }
    public ConsensusCase? ConsensusCase { get; set; }
    public ICollection<AiTopicResult> TopicResults { get; set; } = new List<AiTopicResult>();
}

public sealed class AiTopicResult
{
    public Guid Id { get; set; }
    public Guid AiEvaluationId { get; set; }
    public string TopicCode { get; set; } = string.Empty;
    public string TopicName { get; set; } = string.Empty;
    public string Verdict { get; set; } = string.Empty;
    public string Reasoning { get; set; } = string.Empty;
    public decimal Confidence { get; set; }
    public AiEvaluation? AiEvaluation { get; set; }
}

public sealed record AiTopicResultContract(string TopicCode, string TopicName, string Verdict, string Reasoning, decimal Confidence);
public sealed record AiEvaluationContract(Guid Id, Guid CaseId, string RequestedBy, string Summary, decimal ReadinessScore, bool IsReadyToClose, DateTimeOffset ExecutedAtUtc, IReadOnlyCollection<AiTopicResultContract> TopicResults);
public sealed record TriggerAiCheckRequest(string RequestedBy);

public static class AiModule
{
    public static IServiceCollection AddAiModule(this IServiceCollection services) => services;

    public static IEndpointRouteBuilder MapAiEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cases/{caseId:guid}/ai").WithTags("AI");

        // POST /api/cases/{id}/ai/check — mock AI 議題檢核
        group.MapPost("/check", async (Guid caseId, TriggerAiCheckRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var entity = await db.Cases
                .Include(x => x.Topics)
                .Include(x => x.Messages)
                .FirstOrDefaultAsync(x => x.Id == caseId, cancellationToken);

            if (entity is null)
            {
                return Results.NotFound();
            }

            // Mock AI 評估：根據議題與訊息數量做簡單判斷
            var topicResults = entity.Topics.Select(topic =>
            {
                var relatedMessages = entity.Messages.Count(m => m.TopicCode == topic.Code);
                var (verdict, confidence) = relatedMessages switch
                {
                    0 => ("PendingDiscussion", 0.1m),
                    1 => ("InDiscussion", 0.4m),
                    2 => ("InDiscussion", 0.6m),
                    _ => topic.Status == CaseTopicStatus.Confirmed ? ("Confirmed", 0.95m) : ("LikelyConfirmed", 0.75m)
                };

                return new AiTopicResult
                {
                    Id = Guid.NewGuid(),
                    TopicCode = topic.Code,
                    TopicName = topic.Name,
                    Verdict = verdict,
                    Reasoning = $"偵測到 {relatedMessages} 則相關訊息，議題狀態：{topic.Status}",
                    Confidence = confidence
                };
            }).ToList();

            var confirmedCount = topicResults.Count(r => r.Verdict is "Confirmed" or "LikelyConfirmed");
            var readinessScore = entity.Topics.Count == 0 ? 0m : (decimal)confirmedCount / entity.Topics.Count;
            var isReady = readinessScore >= 1.0m && entity.Topics.Where(t => t.IsRequired).All(t => t.Status == CaseTopicStatus.Confirmed);

            var evaluation = new AiEvaluation
            {
                Id = Guid.NewGuid(),
                CaseId = caseId,
                RequestedBy = request.RequestedBy.Trim(),
                Summary = $"AI 評估完成：{confirmedCount}/{entity.Topics.Count} 個議題已確認，就緒度 {readinessScore:P0}。",
                ReadinessScore = readinessScore,
                IsReadyToClose = isReady,
                ExecutedAtUtc = DateTimeOffset.UtcNow,
                TopicResults = topicResults
            };

            foreach (var tr in topicResults)
            {
                tr.AiEvaluationId = evaluation.Id;
            }

            db.AiEvaluations.Add(evaluation);
            db.AddCaseAudit(caseId, "ai.check.executed", AuditActorType.AI, request.RequestedBy, $"AI 議題檢核完成，就緒度 {readinessScore:P0}");
            await db.SaveChangesAsync(cancellationToken);

            return Results.Ok(MapContract(evaluation));
        });

        // GET /api/cases/{id}/ai/latest — 最新評估結果
        group.MapGet("/latest", async (Guid caseId, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var evaluation = await db.AiEvaluations
                .Include(x => x.TopicResults)
                .Where(x => x.CaseId == caseId)
                .OrderByDescending(x => x.ExecutedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            return evaluation is null ? Results.NotFound() : Results.Ok(MapContract(evaluation));
        });

        return app;
    }

    private static AiEvaluationContract MapContract(AiEvaluation e) => new(
        e.Id,
        e.CaseId,
        e.RequestedBy,
        e.Summary,
        e.ReadinessScore,
        e.IsReadyToClose,
        e.ExecutedAtUtc,
        e.TopicResults.Select(r => new AiTopicResultContract(r.TopicCode, r.TopicName, r.Verdict, r.Reasoning, r.Confidence)).ToList());
}
