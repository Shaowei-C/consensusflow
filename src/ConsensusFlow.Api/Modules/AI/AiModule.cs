using System.Text.Json;
using System.Text.Json.Serialization;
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

// ─── HTTP AI Service（OpenAI-compatible Chat Completions）───

public sealed class HttpAiService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<HttpAiService> logger) : IAiService
{
    // 對應 OpenAI Chat Completions 回應的最小子集
    private sealed record ChatChoice([property: JsonPropertyName("message")] ChatMessage Message);
    private sealed record ChatMessage([property: JsonPropertyName("content")] string Content);
    private sealed record ChatResponse([property: JsonPropertyName("choices")] List<ChatChoice> Choices);

    // EvaluateTopicReadiness 的 LLM 回應格式
    private sealed record LlmTopicResult(
        [property: JsonPropertyName("code")] string Code,
        [property: JsonPropertyName("verdict")] string Verdict,
        [property: JsonPropertyName("reasoning")] string Reasoning,
        [property: JsonPropertyName("confidence")] decimal Confidence);

    private sealed record LlmReadinessResponse(
        [property: JsonPropertyName("topics")] List<LlmTopicResult> Topics,
        [property: JsonPropertyName("summary")] string Summary,
        [property: JsonPropertyName("isReadyToClose")] bool IsReadyToClose);

    public async Task<CaseReadinessEvaluation> EvaluateTopicReadinessAsync(ConsensusCase entity, CancellationToken cancellationToken = default)
    {
        var topicsJson = JsonSerializer.Serialize(entity.Topics.Select(t => new
        {
            t.Code,
            t.Name,
            t.Status,
            t.IsRequired,
            t.LastSummary,
            MessageCount = entity.Messages.Count(m => m.TopicCode == t.Code)
        }));

        var systemPrompt = """
            你是一個協助追蹤跨部門討論進度的 AI 助手。
            請評估每個議題的就緒狀態，並輸出 JSON 物件（不要輸出任何 markdown 或說明文字），格式如下：
            {
              "topics": [
                {"code": "T1", "verdict": "Confirmed|LikelyConfirmed|InDiscussion|PendingDiscussion|Blocked", "reasoning": "說明", "confidence": 0.95}
              ],
              "summary": "整體評估摘要",
              "isReadyToClose": true
            }
            verdict 值只能是：Confirmed、LikelyConfirmed、InDiscussion、PendingDiscussion、Blocked。
            """;

        var userMessage = $"案件：{entity.Title}（{entity.CaseNumber}）\n議題列表：{topicsJson}";

        try
        {
            var responseText = await CallLlmAsync(systemPrompt, userMessage, cancellationToken);
            var parsed = JsonSerializer.Deserialize<LlmReadinessResponse>(responseText);

            if (parsed is null)
            {
                throw new InvalidOperationException("LLM 回應無法解析為預期格式");
            }

            var topicMap = entity.Topics.ToDictionary(t => t.Code);
            var topicResults = parsed.Topics.Select(r => new TopicReadinessResult(
                r.Code,
                topicMap.TryGetValue(r.Code, out var t) ? t.Name : r.Code,
                r.Verdict,
                r.Reasoning,
                r.Confidence)).ToList();

            var confirmedCount = topicResults.Count(r => r.Verdict is "Confirmed" or "LikelyConfirmed");
            var readinessScore = entity.Topics.Count == 0 ? 0m : (decimal)confirmedCount / entity.Topics.Count;

            return new CaseReadinessEvaluation(topicResults, readinessScore, parsed.IsReadyToClose, parsed.Summary);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "[HttpAI] EvaluateTopicReadinessAsync 失敗，caseId={CaseId}", entity.Id);
            throw new InvalidOperationException($"AI 就緒度評估失敗：{ex.Message}", ex);
        }
    }

    public async Task<string> SummarizeCaseAsync(ConsensusCase entity, CancellationToken cancellationToken = default)
    {
        var confirmedTopics = entity.Topics
            .Where(t => t.Status == CaseTopicStatus.Confirmed)
            .Select(t => $"- {t.Name}：{t.LastSummary}")
            .ToList();

        var systemPrompt = "你是一個協助撰寫跨部門討論結案報告的 AI 助手。請根據提供的資訊，用繁體中文撰寫一段簡潔的案件結案摘要（不超過 150 字）。";
        var userMessage = $"""
            案件名稱：{entity.Title}
            案件編號：{entity.CaseNumber}
            已確認議題（{confirmedTopics.Count} / {entity.Topics.Count}）：
            {string.Join("\n", confirmedTopics.DefaultIfEmpty("（無已確認議題）"))}
            """;

        try
        {
            return await CallLlmAsync(systemPrompt, userMessage, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "[HttpAI] SummarizeCaseAsync 失敗，caseId={CaseId}", entity.Id);
            throw new InvalidOperationException($"AI 案件摘要失敗：{ex.Message}", ex);
        }
    }

    private async Task<string> CallLlmAsync(string systemPrompt, string userMessage, CancellationToken cancellationToken)
    {
        var baseUrl = configuration["ConsensusFlow:AI:BaseUrl"]?.TrimEnd('/') ?? throw new InvalidOperationException("ConsensusFlow:AI:BaseUrl 未設定");
        var apiKey = configuration["ConsensusFlow:AI:ApiKey"] ?? string.Empty;
        var model = configuration["ConsensusFlow:AI:Model"] ?? "gpt-4o-mini";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("ConsensusFlow:AI:ApiKey 未設定。請在 appsettings 或環境變數中提供 API Key，或設定 AI:UseMock=true 使用 Mock 模式。");
        }

        var requestBody = new
        {
            model,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userMessage }
            },
            temperature = 0.3
        };

        var client = httpClientFactory.CreateClient("ai");
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var content = new StringContent(JsonSerializer.Serialize(requestBody), System.Text.Encoding.UTF8, "application/json");
        var response = await client.PostAsync($"{baseUrl}/v1/chat/completions", content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"LLM API 回應錯誤 HTTP {(int)response.StatusCode}：{body}");
        }

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        var chatResponse = JsonSerializer.Deserialize<ChatResponse>(responseJson);
        var text = chatResponse?.Choices?.FirstOrDefault()?.Message?.Content?.Trim();

        if (string.IsNullOrEmpty(text))
        {
            throw new InvalidOperationException("LLM 回應為空");
        }

        logger.LogInformation("[HttpAI] LLM 呼叫成功，model={Model}", model);
        return text;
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
        else
        {
            var timeoutSeconds = configuration.GetValue<int>("ConsensusFlow:AI:TimeoutSeconds", defaultValue: 30);
            services.AddHttpClient("ai", client =>
            {
                client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
            });
            services.AddSingleton<IAiService, HttpAiService>();
        }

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
