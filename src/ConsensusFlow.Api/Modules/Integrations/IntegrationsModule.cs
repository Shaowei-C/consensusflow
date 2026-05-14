using ConsensusFlow.Api.Modules.Cases;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;

namespace ConsensusFlow.Api.Modules.Integrations;

// ─── 介面定義 ───────────────────────────────────────

public interface IBotGroupService
{
    Task<string> CreateGroupAsync(string caseNumber, string groupName, IEnumerable<string> participantEmails, CancellationToken cancellationToken = default);
    Task SendMessageAsync(string externalGroupId, string message, IEnumerable<string> participantEmails, CancellationToken cancellationToken = default);
    Task<string> GetChannelLogAsync(string channelId, CancellationToken cancellationToken = default);
    Task InviteToChannelAsync(string channelId, IEnumerable<string> participantEmails, CancellationToken cancellationToken = default);
    Task<string> GetChannelMembersAsync(string channelId, CancellationToken cancellationToken = default);
}

public interface IWriteBackService
{
    Task WriteResultAsync(string caseNumber, string payloadJson, CancellationToken cancellationToken = default);
}

public interface IWorkflowEventBus
{
    Task PublishAsync<T>(T @event, CancellationToken cancellationToken = default) where T : class;
}

// ─── 事件類型 ─────────────────────────────────────

public sealed record CaseReleasedIntegrationRequested(Guid CaseId);
public sealed record CaseMessageIngested(Guid CaseId, Guid MessageId);

// ─── n8n API Models ───────────────────────────────

public sealed record AiEvaluationResultRequest(bool IsCompleted, string Summary, decimal Confidence);

// ─── Mock 實作 ───────────────────────────────────

public sealed class MockBotGroupService(ILogger<MockBotGroupService> logger) : IBotGroupService
{
    public Task<string> CreateGroupAsync(string caseNumber, string groupName, IEnumerable<string> participantEmails, CancellationToken cancellationToken = default)
    {
        var shortId = Guid.NewGuid().ToString("N")[..6];
        var externalId = $"mock-group-{caseNumber.ToLowerInvariant()}-{shortId}";
        logger.LogInformation("[MockBot] CreateGroupAsync: caseNumber={CaseNumber}, groupName={GroupName}, participants={Participants} → externalId={ExternalId}", caseNumber, groupName, string.Join(", ", participantEmails), externalId);
        return Task.FromResult(externalId);
    }

    public Task SendMessageAsync(string externalGroupId, string message, IEnumerable<string> participantEmails, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[MockBot] SendMessageAsync: groupId={GroupId}, message={Message}, tags={Tags}", externalGroupId, message, string.Join(", ", participantEmails));
        return Task.CompletedTask;
    }

    public Task<string> GetChannelLogAsync(string channelId, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[MockBot] GetChannelLogAsync: channelId={ChannelId}", channelId);
        return Task.FromResult("[]");
    }

    public Task InviteToChannelAsync(string channelId, IEnumerable<string> participantEmails, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[MockBot] InviteToChannelAsync: channelId={ChannelId}, participants={Participants}", channelId, string.Join(", ", participantEmails));
        return Task.CompletedTask;
    }

    public Task<string> GetChannelMembersAsync(string channelId, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[MockBot] GetChannelMembersAsync: channelId={ChannelId}", channelId);
        return Task.FromResult("[]");
    }
}

public sealed class MockWriteBackService(ILogger<MockWriteBackService> logger) : IWriteBackService
{
    public Task WriteResultAsync(string caseNumber, string payloadJson, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[MockWriteBack] WriteResultAsync: caseNumber={CaseNumber}, payload={Payload}", caseNumber, payloadJson);
        return Task.CompletedTask;
    }
}

public sealed class HttpWriteBackService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<HttpWriteBackService> logger) : IWriteBackService
{
    public async Task WriteResultAsync(string caseNumber, string payloadJson, CancellationToken cancellationToken = default)
    {
        var baseUrl = configuration["ConsensusFlow:WriteBack:BaseUrl"] ?? throw new InvalidOperationException("WriteBack:BaseUrl 未設定");
        var endpointPath = configuration["ConsensusFlow:WriteBack:EndpointPath"] ?? "/api/mock-writeback/records";
        var targetSystem = configuration["ConsensusFlow:WriteBack:TargetSystem"] ?? "ERP";

        var client = httpClientFactory.CreateClient("writeback");
        var url = $"{baseUrl.TrimEnd('/')}{endpointPath}";

        var body = new
        {
            caseNumber,
            targetSystem,
            payload = payloadJson,
            sentAtUtc = DateTimeOffset.UtcNow
        };

        var content = new StringContent(
            System.Text.Json.JsonSerializer.Serialize(body),
            System.Text.Encoding.UTF8,
            "application/json");

        logger.LogInformation("[HttpWriteBack] POST {Url} caseNumber={CaseNumber}", url, caseNumber);

        var response = await client.PostAsync(url, content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            logger.LogError("[HttpWriteBack] 回寫失敗 {StatusCode}: {Body}", (int)response.StatusCode, responseBody);
            throw new InvalidOperationException($"WriteBack 回寫失敗，HTTP {(int)response.StatusCode}：{responseBody}");
        }

        logger.LogInformation("[HttpWriteBack] 回寫成功 {StatusCode}", (int)response.StatusCode);
    }
}

// ─── RabbitMQ 事件匯流排（軟連線，失敗時 no-op）─────────────

public sealed class RabbitMqEventBus : IWorkflowEventBus, IDisposable
{
    private readonly IConnection? _connection;
    private readonly IModel? _channel;
    private readonly string _exchangeName;
    private readonly ILogger<RabbitMqEventBus> _logger;

    public RabbitMqEventBus(IConfiguration configuration, ILogger<RabbitMqEventBus> logger)
    {
        _logger = logger;
        _exchangeName = configuration["ConsensusFlow:Messaging:ExchangeName"] ?? "consensusflow.events";

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = configuration["ConsensusFlow:Messaging:HostName"] ?? "localhost",
                Port = int.TryParse(configuration["ConsensusFlow:Messaging:Port"], out var port) ? port : 5672,
                UserName = configuration["ConsensusFlow:Messaging:UserName"] ?? "guest",
                Password = configuration["ConsensusFlow:Messaging:Password"] ?? "guest",
                RequestedConnectionTimeout = TimeSpan.FromSeconds(3),
                SocketReadTimeout = TimeSpan.FromSeconds(3),
                SocketWriteTimeout = TimeSpan.FromSeconds(3)
            };

            _connection = factory.CreateConnection("consensusflow-api");
            _channel = _connection.CreateModel();
            _channel.ExchangeDeclare(_exchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
            _logger.LogInformation("RabbitMQ 連線成功：{Host}", factory.HostName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("RabbitMQ 連線失敗，改用 no-op 模式。原因：{Message}", ex.Message);
            _connection = null;
            _channel = null;
        }
    }

    public Task PublishAsync<T>(T @event, CancellationToken cancellationToken = default) where T : class
    {
        if (_channel is null)
        {
            _logger.LogDebug("[NoOp] PublishAsync skipped (RabbitMQ unavailable): {EventType}", typeof(T).Name);
            return Task.CompletedTask;
        }

        try
        {
            var routingKey = typeof(T).Name.ToLowerInvariant();
            var body = System.Text.Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(@event));
            var props = _channel.CreateBasicProperties();
            props.ContentType = "application/json";
            props.DeliveryMode = 2; // persistent
            _channel.BasicPublish(_exchangeName, routingKey, props, body);
            _logger.LogDebug("Published event {EventType} to exchange {Exchange}", typeof(T).Name, _exchangeName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("RabbitMQ publish failed for {EventType}: {Message}", typeof(T).Name, ex.Message);
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
    }
}

// ─── 模組註冊 ────────────────────────────────────

public static class IntegrationsModule
{
    public static IServiceCollection AddIntegrationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        // 註冊 HR 員工查詢服務
        services.AddScoped<IHrEmployeeService, HrEmployeeService>();

        // 判斷是否使用真實的 N8N Bot (根據設定或預設不開啟以避免測試發送)
        var useMockBot = configuration.GetValue<bool>("ConsensusFlow:N8N:UseMockBot", defaultValue: false);
        if (useMockBot)
        {
            services.AddSingleton<IBotGroupService, MockBotGroupService>();
        }
        else
        {
            services.AddHttpClient("n8n-webhook");
            services.AddSingleton<IBotGroupService, N8nBotGroupService>();
        }

        var useMock = configuration.GetValue<bool>("ConsensusFlow:WriteBack:UseMock", defaultValue: true);
        if (useMock)
        {
            services.AddSingleton<IWriteBackService, MockWriteBackService>();
        }
        else
        {
            services.AddHttpClient("writeback");
            services.AddSingleton<IWriteBackService, HttpWriteBackService>();
        }

        services.AddSingleton<IWorkflowEventBus, RabbitMqEventBus>();
        
        // 註冊背景事件消費者
        services.AddHostedService<IntegrationBackgroundWorker>();

        return services;
    }

    public static IEndpointRouteBuilder MapIntegrationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/integrations").WithTags("Integrations");

        group.MapGet("/status", (IBotGroupService bot, IWriteBackService writeBack) =>
            Results.Ok(new
            {
                botService = bot.GetType().Name,
                writeBackService = writeBack.GetType().Name,
                status = "operational"
            }));

        group.MapGet("/channels/{channelId}/active-topic", async (string channelId, ConsensusFlow.Api.Infrastructure.Persistence.ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var caseEntity = await db.Cases
                .Include(x => x.DiscussionGroup)
                .Include(x => x.Topics.OrderBy(t => t.SortOrder))
                .FirstOrDefaultAsync(x => x.DiscussionGroup != null && x.DiscussionGroup.ExternalGroupId == channelId, cancellationToken);

            if (caseEntity is null) return Results.NotFound(new { message = "Channel not found." });

            var activeTopic = caseEntity.Topics.FirstOrDefault(x => x.Status == ConsensusFlow.Api.Modules.Cases.CaseTopicStatus.InDiscussion);
            if (activeTopic is null) return Results.NotFound(new { message = "No active topic." });

            var templateTopic = activeTopic.TemplateTopicId.HasValue 
                ? await db.TemplateTopics.FirstOrDefaultAsync(x => x.Id == activeTopic.TemplateTopicId.Value, cancellationToken)
                : null;

            return Results.Ok(new
            {
                caseId = caseEntity.Id,
                topicId = activeTopic.Id,
                topicCode = activeTopic.Code,
                topicName = activeTopic.Name,
                aiInstructions = templateTopic?.AiInstructions ?? "",
                completionCriteria = templateTopic?.CompletionCriteria ?? "",
                triggersJson = templateTopic?.TriggersJson ?? "",
                workflowStateJson = activeTopic.WorkflowStateJson,
                currentStageId = activeTopic.CurrentStageId,
                currentStageName = activeTopic.CurrentStageName
            });
        });

        group.MapPost("/topics/{topicId:guid}/evaluate", async (Guid topicId, AiEvaluationResultRequest request, ConsensusFlow.Api.Infrastructure.Persistence.ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var topic = await db.CaseTopics.Include(x => x.ConsensusCase).ThenInclude(c => c!.Topics).FirstOrDefaultAsync(x => x.Id == topicId, cancellationToken);
            if (topic is null) return Results.NotFound();

            topic.LastSummary = request.Summary;
            topic.LastConfidence = request.Confidence;

            if (request.IsCompleted)
            {
                topic.Status = ConsensusFlow.Api.Modules.Cases.CaseTopicStatus.Confirmed;
                topic.ConfirmedBy = "AI";
                topic.ConfirmationSource = ConsensusFlow.Api.Modules.Cases.TopicConfirmationSource.AI;
                topic.ConfirmedAtUtc = DateTimeOffset.UtcNow;
                
                if (topic.ConsensusCase != null)
                {
                    topic.ConsensusCase.Status = ConsensusFlow.Api.Modules.Cases.CaseWorkflow.ResolveProgressStatus(topic.ConsensusCase.Topics, hasConflicts: false);
                }
            }
            
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(new { message = "Evaluation recorded." });
        });

        // ─── 排程輪詢使用：列出所有有 Zoom Channel 且正在討論中的案件 ───
        group.MapGet("/active-channels", async (ConsensusFlow.Api.Infrastructure.Persistence.ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var activeCases = await db.Cases
                .Include(x => x.DiscussionGroup)
                .Include(x => x.Topics.OrderBy(t => t.SortOrder))
                .Where(x =>
                    x.DiscussionGroup != null &&
                    x.DiscussionGroup.Status == DiscussionGroupStatus.Active &&
                    x.DiscussionGroup.ExternalGroupId != null &&
                    (x.Status == CaseStatus.Released || x.Status == CaseStatus.InDiscussion))
                .ToListAsync(cancellationToken);

            var result = activeCases.Select(c =>
            {
                var activeTopic = c.Topics.FirstOrDefault(t => t.Status == CaseTopicStatus.InDiscussion);
                return new
                {
                    caseId = c.Id,
                    caseNumber = c.CaseNumber,
                    channelId = c.DiscussionGroup!.ExternalGroupId,
                    hasActiveTopic = activeTopic != null,
                    activeTopicId = activeTopic?.Id,
                    activeTopicName = activeTopic?.Name
                };
            }).ToList();

            return Results.Ok(result);
        });

        return app;
    }
}
