using ConsensusFlow.Api.Infrastructure.Persistence;
using ConsensusFlow.Api.Modules.Audit;
using ConsensusFlow.Api.Modules.Cases;
using Microsoft.EntityFrameworkCore;

namespace ConsensusFlow.Api.Modules.AI;

// ─── DB 實體 ───────────────────────────────────────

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

// ─── 服務介面與 DTO ──────────────────────────────────

public sealed record TopicReadinessResult(
    string TopicCode,
    string TopicName,
    string Verdict,
    string Reasoning,
    decimal Confidence);

public sealed record CaseReadinessEvaluation(
    IReadOnlyList<TopicReadinessResult> TopicResults,
    decimal ReadinessScore,
    bool IsReadyToClose,
    string Summary);

public interface IAiService
{
    Task<CaseReadinessEvaluation> EvaluateTopicReadinessAsync(ConsensusCase entity, CancellationToken cancellationToken = default);
    Task<string> SummarizeCaseAsync(ConsensusCase entity, CancellationToken cancellationToken = default);
}

// ─── Mock 實作（Heuristic，不呼叫 LLM）──────────────────

public sealed class MockAiService(ILogger<MockAiService> logger) : IAiService
{
    public Task<CaseReadinessEvaluation> EvaluateTopicReadinessAsync(ConsensusCase entity, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[MockAI] EvaluateTopicReadiness: caseId={CaseId}", entity.Id);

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

            return new TopicReadinessResult(
                topic.Code,
                topic.Name,
                verdict,
                $"偵測到 {relatedMessages} 則相關訊息，議題狀態：{topic.Status}",
                confidence);
        }).ToList();

        var confirmedCount = topicResults.Count(r => r.Verdict is "Confirmed" or "LikelyConfirmed");
        var readinessScore = entity.Topics.Count == 0 ? 0m : (decimal)confirmedCount / entity.Topics.Count;
        var isReady = readinessScore >= 1.0m && entity.Topics.Where(t => t.IsRequired).All(t => t.Status == CaseTopicStatus.Confirmed);
        var summary = $"AI 評估完成：{confirmedCount}/{entity.Topics.Count} 個議題已確認，就緒度 {readinessScore:P0}。";

        return Task.FromResult(new CaseReadinessEvaluation(topicResults, readinessScore, isReady, summary));
    }

    public Task<string> SummarizeCaseAsync(ConsensusCase entity, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[MockAI] SummarizeCase: caseId={CaseId}", entity.Id);

        var confirmedCount = entity.Topics.Count(t => t.Status == CaseTopicStatus.Confirmed);
        var summary = $"{entity.Title} 討論完成。共 {entity.Topics.Count} 個議題，{confirmedCount} 個已確認。";
        return Task.FromResult(summary);
    }
}

// ─── API 合約 ────────────────────────────────────

public sealed record AiTopicResultContract(string TopicCode, string TopicName, string Verdict, string Reasoning, decimal Confidence);
public sealed record AiEvaluationContract(Guid Id, Guid CaseId, string RequestedBy, string Summary, decimal ReadinessScore, bool IsReadyToClose, DateTimeOffset ExecutedAtUtc, IReadOnlyCollection<AiTopicResultContract> TopicResults);
public sealed record TriggerAiCheckRequest(string RequestedBy);

// ─── 模組註冊 ────────────────────────────────────

public static class AiModule
{
    public static IServiceCollection AddAiModule(this IServiceCollection services, IConfiguration configuration)
    {
        var useMock = configuration.GetValue<bool>("ConsensusFlow:AI:UseMock", defaultValue: true);
        if (useMock)
        {
            services.AddSingleton<IAiService, MockAiService>();
        }
        // 未來可在此加 else 分支注入 HttpAiService

        return services;
    }

    public static IEndpointRouteBuilder MapAiEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cases/{caseId:guid}/ai").WithTags("AI");

        // POST /api/cases/{id}/ai/check — 觸發 AI 議題就緒度評估
        group.MapPost("/check", async (Guid caseId, TriggerAiCheckRequest request, ConsensusFlowDbContext db, IAiService aiService, CancellationToken cancellationToken) =>
        {
            var entity = await db.Cases
                .Include(x => x.Topics)
                .Include(x => x.Messages)
                .FirstOrDefaultAsync(x => x.Id == caseId, cancellationToken);

            if (entity is null)
            {
                return Results.NotFound();
            }

            var result = await aiService.EvaluateTopicReadinessAsync(entity, cancellationToken);

            var evaluation = new AiEvaluation
            {
                Id = Guid.NewGuid(),
                CaseId = caseId,
                RequestedBy = request.RequestedBy.Trim(),
                Summary = result.Summary,
                ReadinessScore = result.ReadinessScore,
                IsReadyToClose = result.IsReadyToClose,
                ExecutedAtUtc = DateTimeOffset.UtcNow,
                TopicResults = result.TopicResults.Select(r => new AiTopicResult
                {
                    Id = Guid.NewGuid(),
                    TopicCode = r.TopicCode,
                    TopicName = r.TopicName,
                    Verdict = r.Verdict,
                    Reasoning = r.Reasoning,
                    Confidence = r.Confidence
                }).ToList()
            };

            foreach (var tr in evaluation.TopicResults)
            {
                tr.AiEvaluationId = evaluation.Id;
            }

            db.AiEvaluations.Add(evaluation);
            db.AddCaseAudit(caseId, "ai.check.executed", AuditActorType.AI, request.RequestedBy, $"AI 議題檢核完成，就緒度 {result.ReadinessScore:P0}");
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
