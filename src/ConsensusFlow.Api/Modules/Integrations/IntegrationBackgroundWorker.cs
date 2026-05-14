using System.Text.Json;
using ConsensusFlow.Api.Infrastructure.Persistence;
using ConsensusFlow.Api.Modules.Cases;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ConsensusFlow.Api.Modules.Integrations;

public sealed class IntegrationBackgroundWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<IntegrationBackgroundWorker> _logger;
    private readonly IConfiguration _configuration;
    private IConnection? _connection;
    private IModel? _channel;
    private string _queueName = string.Empty;

    public IntegrationBackgroundWorker(IServiceProvider serviceProvider, ILogger<IntegrationBackgroundWorker> logger, IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _configuration = configuration;
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        var exchangeName = _configuration["ConsensusFlow:Messaging:ExchangeName"] ?? "consensusflow.events";
        _queueName = _configuration["ConsensusFlow:Messaging:QueueName"] ?? "consensusflow.mvp";

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _configuration["ConsensusFlow:Messaging:HostName"] ?? "localhost",
                Port = int.TryParse(_configuration["ConsensusFlow:Messaging:Port"], out var port) ? port : 5672,
                UserName = _configuration["ConsensusFlow:Messaging:UserName"] ?? "guest",
                Password = _configuration["ConsensusFlow:Messaging:Password"] ?? "guest",
                DispatchConsumersAsync = true // 允許非同步 Consumer
            };

            _connection = factory.CreateConnection("consensusflow-worker");
            _channel = _connection.CreateModel();

            _channel.ExchangeDeclare(exchangeName, ExchangeType.Topic, durable: true, autoDelete: false);
            _channel.QueueDeclare(_queueName, durable: true, exclusive: false, autoDelete: false);
            
            // 綁定 CaseReleasedIntegrationRequested 事件
            var routingKey = nameof(CaseReleasedIntegrationRequested).ToLowerInvariant();
            _channel.QueueBind(_queueName, exchangeName, routingKey);

            _logger.LogInformation("IntegrationBackgroundWorker: RabbitMQ consumer connected and bound to {QueueName}", _queueName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("IntegrationBackgroundWorker: RabbitMQ connection failed. Worker will idle. Reason: {Message}", ex.Message);
            _connection = null;
            _channel = null;
        }

        return base.StartAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_channel is null)
        {
            // RabbitMQ 不可用，直接退出
            return;
        }

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var message = System.Text.Encoding.UTF8.GetString(body);
                var routingKey = ea.RoutingKey;

                _logger.LogInformation("IntegrationBackgroundWorker received message: {RoutingKey}", routingKey);

                if (routingKey == nameof(CaseReleasedIntegrationRequested).ToLowerInvariant())
                {
                    var @event = JsonSerializer.Deserialize<CaseReleasedIntegrationRequested>(message);
                    if (@event != null)
                    {
                        await ProcessCaseReleasedAsync(@event, stoppingToken);
                    }
                }

                _channel.BasicAck(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing RabbitMQ message. Nack-ing.");
                // 為了避免無限重試，這裡發生例外直接 Nack 並不重新放回佇列
                _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
            }
        };

        _channel.BasicConsume(queue: _queueName, autoAck: false, consumer: consumer);

        // 保持 Worker 運行
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task ProcessCaseReleasedAsync(CaseReleasedIntegrationRequested @event, CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ConsensusFlowDbContext>();
        var botService = scope.ServiceProvider.GetRequiredService<IBotGroupService>();
        var hrService = scope.ServiceProvider.GetRequiredService<IHrEmployeeService>();

        var caseEntity = await db.Cases
            .Include(x => x.Participants)
            .Include(x => x.DiscussionGroup)
            .FirstOrDefaultAsync(x => x.Id == @event.CaseId, cancellationToken);

        if (caseEntity is null || caseEntity.DiscussionGroup is null)
        {
            _logger.LogWarning("Case {CaseId} or its DiscussionGroup not found.", @event.CaseId);
            return;
        }

        // 1. 從 HR 系統查詢人員的 Zoom 帳號 (Email)
        var participantNames = caseEntity.Participants.Select(x => x.Name).ToList();
        var emailMap = await hrService.GetEmployeeZoomEmailsAsync(participantNames, cancellationToken);
        
        var validEmails = emailMap.Values.Where(e => !string.IsNullOrWhiteSpace(e)).ToList();
        
        if (validEmails.Count == 0)
        {
            _logger.LogWarning("Case {CaseId}: 找不到任何參與者的 Zoom Email，仍嘗試建立空群組", @event.CaseId);
        }

        // 2. 呼叫 n8n Webhook 建立群組
        var groupName = $"#{caseEntity.CaseNumber}-{caseEntity.Title}";
        if (groupName.Length > 64) groupName = groupName[..64]; // Zoom 頻道名稱限制

        // 我們修改 IBotGroupService，讓他可以接受 Emails 清單
        var channelId = await botService.CreateGroupAsync(caseEntity.CaseNumber, groupName, validEmails, cancellationToken);

        if (!string.IsNullOrEmpty(channelId))
        {
            // 發送案件啟動提醒訊息 (並 Tag 人員)
            var message = $"案件 {caseEntity.CaseNumber} 已發起討論，請相關人員留意。";
            await botService.SendMessageAsync(channelId, message, validEmails, cancellationToken);

            // 3. 更新資料庫
            caseEntity.DiscussionGroup.ExternalGroupId = channelId;
            caseEntity.DiscussionGroup.Status = DiscussionGroupStatus.Active;
            caseEntity.DiscussionGroup.ActivatedAtUtc = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Case {CaseId} DiscussionGroup activated with Zoom Channel {ChannelId}", @event.CaseId, channelId);
        }
        else
        {
            caseEntity.DiscussionGroup.Status = DiscussionGroupStatus.Failed;
            await db.SaveChangesAsync(cancellationToken);
            _logger.LogError("Case {CaseId} DiscussionGroup failed to create Zoom Channel", @event.CaseId);
        }
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
