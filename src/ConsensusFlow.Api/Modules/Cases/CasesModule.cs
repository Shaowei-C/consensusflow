using ConsensusFlow.Api.Infrastructure.Persistence;
using ConsensusFlow.Api.Modules.Audit;
using ConsensusFlow.Api.Modules.Integrations;
using ConsensusFlow.Api.Modules.Templates;
using Microsoft.EntityFrameworkCore;

namespace ConsensusFlow.Api.Modules.Cases;

public enum CaseStatus
{
    Draft,
    Released,
    InDiscussion,
    PendingConfirmation,
    ReadyToClose,
    Closed,
    Archived,
    Voided
}

public enum CasePriority
{
    Normal,
    High,
    Urgent
}

public enum ParticipantRole
{
    Responder,  // 回復人員：需要確認/回饋
    FYI,        // 知會者：僅抄送
}

public enum ParticipantJoinStatus
{
    Invited,
    Joined,
    PendingAcceptance,
    Offline
}

public enum CaseTopicStatus
{
    NotStarted,
    InDiscussion,
    Confirmed,
    Blocked
}

public enum TopicConfirmationSource
{
    Manual,
    AI,
    Mixed
}

public enum DiscussionGroupStatus
{
    PendingProvisioning,
    Active,
    Dissolved,
    Failed
}

public enum MessageType
{
    Human,
    System,
    AI
}

public sealed class ConsensusCase
{
    public Guid Id { get; set; }
    public Guid TemplateVersionId { get; set; }
    public string TemplateCode { get; set; } = string.Empty;
    public string TemplateVersionLabel { get; set; } = string.Empty;
    public string CaseNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string PartNumber { get; set; } = string.Empty;
    public string RequestingDepartment { get; set; } = string.Empty;
    public string Background { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public string InitiatorName { get; set; } = string.Empty;
    public string? ProjectCode { get; set; }
    public CasePriority Priority { get; set; }
    public CaseStatus Status { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? ReleasedAtUtc { get; set; }
    public DateTimeOffset? ClosedAtUtc { get; set; }
    public DateTimeOffset? ArchivedAtUtc { get; set; }
    public TemplateVersion? TemplateVersion { get; set; }
    public ICollection<CaseFieldValue> FieldValues { get; set; } = new List<CaseFieldValue>();
    public ICollection<CaseParticipant> Participants { get; set; } = new List<CaseParticipant>();
    public ICollection<CaseTopic> Topics { get; set; } = new List<CaseTopic>();
    public ICollection<GroupMessage> Messages { get; set; } = new List<GroupMessage>();
    public ICollection<Modules.AI.AiEvaluation> AiEvaluations { get; set; } = new List<Modules.AI.AiEvaluation>();
    public ICollection<Modules.Closure.FinalOutputDraft> FinalOutputDrafts { get; set; } = new List<Modules.Closure.FinalOutputDraft>();
    public ICollection<Modules.Closure.WriteBackRecord> WriteBackRecords { get; set; } = new List<Modules.Closure.WriteBackRecord>();
    public DiscussionGroup? DiscussionGroup { get; set; }
}

public sealed class CaseFieldValue
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public string FieldKey { get; set; } = string.Empty;
    public string FieldLabel { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public ConsensusCase? ConsensusCase { get; set; }
}

public sealed class CaseParticipant
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string RoleTitle { get; set; } = string.Empty;
    public string Responsibility { get; set; } = string.Empty;
    public ParticipantRole ParticipantRole { get; set; }
    public ParticipantJoinStatus JoinStatus { get; set; }
    public ConsensusCase? ConsensusCase { get; set; }
}

public sealed class CaseTopic
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public Guid? TemplateTopicId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string OwnerDepartmentHint { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public int SortOrder { get; set; }
    public CaseTopicStatus Status { get; set; }
    public string? LastSummary { get; set; }
    public decimal? LastConfidence { get; set; }
    public TopicConfirmationSource? ConfirmationSource { get; set; }
    public string? ConfirmedBy { get; set; }
    public DateTimeOffset? ConfirmedAtUtc { get; set; }
    public ConsensusCase? ConsensusCase { get; set; }
    public ICollection<CaseTopicOwner> Owners { get; set; } = new List<CaseTopicOwner>();
}

public sealed class CaseTopicOwner
{
    public Guid Id { get; set; }
    public Guid TopicId { get; set; }
    public string EmployeeId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public CaseTopic? Topic { get; set; }
}

public sealed class DiscussionGroup
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? ExternalGroupId { get; set; }
    public DiscussionGroupStatus Status { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? ActivatedAtUtc { get; set; }
    public DateTimeOffset? DissolvedAtUtc { get; set; }
    public ConsensusCase? ConsensusCase { get; set; }
}

public sealed class GroupMessage
{
    public Guid Id { get; set; }
    public Guid CaseId { get; set; }
    public string ExternalMessageId { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string? SenderDepartment { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? TopicCode { get; set; }
    public MessageType MessageType { get; set; }
    public bool IsAiGenerated { get; set; }
    public DateTimeOffset SentAtUtc { get; set; }
    public DateTimeOffset IngestedAtUtc { get; set; }
    public ConsensusCase? ConsensusCase { get; set; }
}

public sealed record CaseParticipantInput(string Name, string Department, string RoleTitle, string Responsibility, ParticipantRole ParticipantRole, ParticipantJoinStatus JoinStatus);
public sealed record CaseTopicOwnerInput(string EmployeeId, string Name, string Department);
public sealed record CreateCaseRequest(Guid TemplateVersionId, string PartNumber, string RequestingDepartment, string Background, DateOnly DueDate, string InitiatorName, string? ProjectCode, CasePriority Priority, string? Title, IReadOnlyCollection<CaseParticipantInput>? Participants, Dictionary<string, string>? AdditionalFieldValues, Dictionary<string, IReadOnlyCollection<CaseTopicOwnerInput>>? TopicOwners);
public sealed record UpdateCaseDraftRequest(string PartNumber, string RequestingDepartment, string Background, DateOnly DueDate, string InitiatorName, string? ProjectCode, CasePriority Priority, string? Title, Dictionary<string, string>? AdditionalFieldValues);
public sealed record AssignParticipantsRequest(string UpdatedBy, IReadOnlyCollection<CaseParticipantInput> Participants);
public sealed record ReleaseCaseRequest(string RequestedBy);
public sealed record VoidCaseRequest(string RequestedBy, string Reason);
public sealed record ConfirmTopicRequest(string ConfirmedBy, string Summary, TopicConfirmationSource Source);
public sealed record MockMessageIngestionRequest(string SenderName, string? SenderDepartment, string Content, string? ExternalMessageId, DateTimeOffset? SentAtUtc, string? TopicCode);
public sealed record CaseFieldValueContract(string Key, string Label, string Value, int SortOrder);
public sealed record CaseParticipantContract(Guid Id, string Name, string Department, string RoleTitle, string Responsibility, ParticipantRole ParticipantRole, ParticipantJoinStatus JoinStatus);
public sealed record CaseTopicOwnerContract(string EmployeeId, string Name, string Department);
public sealed record CaseTopicContract(Guid Id, string Code, string Name, string Description, string OwnerDepartmentHint, bool IsRequired, int SortOrder, CaseTopicStatus Status, string? LastSummary, decimal? LastConfidence, TopicConfirmationSource? ConfirmationSource, string? ConfirmedBy, DateTimeOffset? ConfirmedAtUtc, IReadOnlyCollection<CaseTopicOwnerContract> Owners);
public sealed record DiscussionGroupContract(Guid Id, string Provider, string Name, string? ExternalGroupId, DiscussionGroupStatus Status, DateTimeOffset CreatedAtUtc, DateTimeOffset? ActivatedAtUtc, DateTimeOffset? DissolvedAtUtc);
public sealed record GroupMessageContract(Guid Id, string ExternalMessageId, string SenderName, string? SenderDepartment, string Content, string? TopicCode, MessageType MessageType, bool IsAiGenerated, DateTimeOffset SentAtUtc);
public sealed record CaseSummaryContract(Guid Id, string CaseNumber, string Title, string PartNumber, string RequestingDepartment, CaseStatus Status, CasePriority Priority, DateOnly DueDate, int TopicCount, int ConfirmedTopicCount, string? DiscussionGroupName, bool ReadyToClose);
public sealed record CaseDetailContract(Guid Id, string CaseNumber, string Title, string PartNumber, string RequestingDepartment, string Background, string InitiatorName, string? ProjectCode, string TemplateCode, string TemplateVersionLabel, CaseStatus Status, CasePriority Priority, DateOnly DueDate, DateTimeOffset CreatedAtUtc, DateTimeOffset? ReleasedAtUtc, DateTimeOffset? ClosedAtUtc, DateTimeOffset? ArchivedAtUtc, IReadOnlyCollection<CaseFieldValueContract> FieldValues, IReadOnlyCollection<CaseParticipantContract> Participants, IReadOnlyCollection<CaseTopicContract> Topics, DiscussionGroupContract? DiscussionGroup, string? LatestAiSummary, bool ReadyToClose, bool HasSuccessfulWriteBack);

public static class CaseWorkflow
{
    public static CaseStatus ResolveProgressStatus(IEnumerable<CaseTopic> topics, bool hasConflicts)
    {
        var requiredTopics = topics.Where(x => x.IsRequired).ToList();
        if (requiredTopics.Count == 0)
        {
            return hasConflicts ? CaseStatus.PendingConfirmation : CaseStatus.ReadyToClose;
        }

        if (requiredTopics.All(x => x.Status == CaseTopicStatus.Confirmed) && !hasConflicts)
        {
            return CaseStatus.ReadyToClose;
        }

        if (requiredTopics.Any(x => x.Status is CaseTopicStatus.NotStarted or CaseTopicStatus.Blocked) || hasConflicts)
        {
            return CaseStatus.InDiscussion;
        }

        return CaseStatus.PendingConfirmation;
    }

    public static string InferTopicCode(string content)
    {
        var normalized = content.ToLowerInvariant();
        if (normalized.Contains("技術") || normalized.Contains("pcb") || normalized.Contains("電氣") || normalized.Contains("替換"))
        {
            return "technical-feasibility";
        }

        if (normalized.Contains("時程") || normalized.Contains("交貨") || normalized.Contains("2 週") || normalized.Contains("4/15"))
        {
            return "schedule-impact";
        }

        if (normalized.Contains("品質") || normalized.Contains("ipc") || normalized.Contains("測試") || normalized.Contains("aql"))
        {
            return "quality-concern";
        }

        if (normalized.Contains("成本") || normalized.Contains("報價") || normalized.Contains("lead time") || normalized.Contains("漲幅") || normalized.Contains("供應商"))
        {
            return "cost-impact";
        }

        if (normalized.Contains("負責人") || normalized.Contains("窗口") || normalized.Contains("owner"))
        {
            return "owner-assignment";
        }

        return string.Empty;
    }
}

public static class CaseNumberGenerator
{
    public static async Task<string> NextAsync(ConsensusFlowDbContext db, CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"CF-{year}-";
        var current = await db.Cases.CountAsync(x => x.CaseNumber.StartsWith(prefix), cancellationToken);
        return $"{prefix}{current + 1:0000}";
    }
}

public static class CaseModule
{
    public static IServiceCollection AddCasesModule(this IServiceCollection services) => services;

    public static IEndpointRouteBuilder MapCaseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cases").WithTags("Cases");

        group.MapGet("/", async (ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var items = await db.Cases
                .Include(x => x.Topics)
                .Include(x => x.DiscussionGroup)
                .OrderByDescending(x => x.CreatedAtUtc)
                .ToListAsync(cancellationToken);

            return Results.Ok(items.Select(MapSummary));
        });

        group.MapGet("/{caseId:guid}", async (Guid caseId, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var entity = await LoadCaseDetail(db, caseId, cancellationToken);
            return entity is null ? Results.NotFound() : Results.Ok(await MapDetail(db, entity, cancellationToken));
        });

        group.MapPost("/", async (CreateCaseRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var templateVersion = await db.TemplateVersions
                .Include(x => x.FormTemplate)
                .Include(x => x.Fields.OrderBy(f => f.SortOrder))
                .Include(x => x.Topics.OrderBy(t => t.SortOrder))
                .FirstOrDefaultAsync(x => x.Id == request.TemplateVersionId, cancellationToken);

            if (templateVersion is null)
            {
                return Results.BadRequest(new { message = "Template version not found." });
            }

            var caseEntity = new ConsensusCase
            {
                Id = Guid.NewGuid(),
                TemplateVersionId = templateVersion.Id,
                TemplateCode = templateVersion.FormTemplate?.Code ?? string.Empty,
                TemplateVersionLabel = $"v{templateVersion.VersionNumber}",
                CaseNumber = await CaseNumberGenerator.NextAsync(db, cancellationToken),
                Title = string.IsNullOrWhiteSpace(request.Title) ? $"{templateVersion.FormTemplate?.Name ?? "案件"} — PN {request.PartNumber}" : request.Title.Trim(),
                PartNumber = request.PartNumber.Trim(),
                RequestingDepartment = request.RequestingDepartment.Trim(),
                Background = request.Background.Trim(),
                DueDate = request.DueDate,
                InitiatorName = request.InitiatorName.Trim(),
                ProjectCode = request.ProjectCode?.Trim(),
                Priority = request.Priority,
                Status = CaseStatus.Draft,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };

            var fieldLookup = request.AdditionalFieldValues ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var field in templateVersion.Fields.OrderBy(x => x.SortOrder))
            {
                var value = ResolveFieldValue(field.Key, request, fieldLookup);
                if (field.IsRequired && string.IsNullOrWhiteSpace(value))
                {
                    return Results.BadRequest(new { message = $"Missing required field '{field.Label}' ({field.Key})." });
                }

                caseEntity.FieldValues.Add(new CaseFieldValue
                {
                    Id = Guid.NewGuid(),
                    CaseId = caseEntity.Id,
                    FieldKey = field.Key,
                    FieldLabel = field.Label,
                    Value = value,
                    SortOrder = field.SortOrder
                });
            }

            var topicOwnersByCode = request.TopicOwners ?? new Dictionary<string, IReadOnlyCollection<CaseTopicOwnerInput>>();
            foreach (var topic in templateVersion.Topics.OrderBy(x => x.SortOrder))
            {
                var caseTopic = new CaseTopic
                {
                    Id = Guid.NewGuid(),
                    CaseId = caseEntity.Id,
                    TemplateTopicId = topic.Id,
                    Code = topic.Code,
                    Name = topic.Name,
                    Description = topic.Description,
                    OwnerDepartmentHint = topic.OwnerDepartmentHint,
                    IsRequired = topic.IsRequired,
                    SortOrder = topic.SortOrder,
                    Status = CaseTopicStatus.NotStarted
                };
                if (topicOwnersByCode.TryGetValue(topic.Code, out var owners))
                {
                    foreach (var o in owners)
                        caseTopic.Owners.Add(new CaseTopicOwner { Id = Guid.NewGuid(), TopicId = caseTopic.Id, EmployeeId = o.EmployeeId, Name = o.Name, Department = o.Department });
                }
                caseEntity.Topics.Add(caseTopic);
            }

            foreach (var participant in request.Participants ?? Array.Empty<CaseParticipantInput>())
            {
                caseEntity.Participants.Add(MapParticipant(caseEntity.Id, participant));
            }

            db.Cases.Add(caseEntity);
            db.AddCaseAudit(caseEntity.Id, "case.created", AuditActorType.User, caseEntity.InitiatorName, $"建立案件 {caseEntity.CaseNumber}", new { caseEntity.Title, caseEntity.TemplateCode });
            await db.SaveChangesAsync(cancellationToken);

            var detail = await LoadCaseDetail(db, caseEntity.Id, cancellationToken);
            return Results.Created($"/api/cases/{caseEntity.Id}", await MapDetail(db, detail!, cancellationToken));
        });

        group.MapPut("/{caseId:guid}/draft", async (Guid caseId, UpdateCaseDraftRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var entity = await db.Cases.Include(x => x.FieldValues).FirstOrDefaultAsync(x => x.Id == caseId, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            if (entity.Status != CaseStatus.Draft)
            {
                return Results.BadRequest(new { message = "Only draft cases can be edited." });
            }

            entity.PartNumber = request.PartNumber.Trim();
            entity.RequestingDepartment = request.RequestingDepartment.Trim();
            entity.Background = request.Background.Trim();
            entity.DueDate = request.DueDate;
            entity.InitiatorName = request.InitiatorName.Trim();
            entity.ProjectCode = request.ProjectCode?.Trim();
            entity.Priority = request.Priority;
            entity.Title = string.IsNullOrWhiteSpace(request.Title) ? entity.Title : request.Title.Trim();

            var lookup = request.AdditionalFieldValues ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var fieldValue in entity.FieldValues)
            {
                fieldValue.Value = ResolveFieldValue(fieldValue.FieldKey, request, lookup);
            }

            db.AddCaseAudit(entity.Id, "case.draft.updated", AuditActorType.User, request.InitiatorName, $"更新草稿案件 {entity.CaseNumber}");
            await db.SaveChangesAsync(cancellationToken);
            var detail = await LoadCaseDetail(db, entity.Id, cancellationToken);
            return Results.Ok(await MapDetail(db, detail!, cancellationToken));
        });

        group.MapPut("/{caseId:guid}/participants", async (Guid caseId, AssignParticipantsRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var entity = await db.Cases.Include(x => x.Participants).FirstOrDefaultAsync(x => x.Id == caseId, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            db.CaseParticipants.RemoveRange(entity.Participants);
            entity.Participants.Clear();
            foreach (var participant in request.Participants)
            {
                entity.Participants.Add(MapParticipant(caseId, participant));
            }

            db.AddCaseAudit(entity.Id, "case.participants.assigned", AuditActorType.User, request.UpdatedBy, $"更新參與者，共 {entity.Participants.Count} 人");
            await db.SaveChangesAsync(cancellationToken);
            var detail = await LoadCaseDetail(db, entity.Id, cancellationToken);
            return Results.Ok(await MapDetail(db, detail!, cancellationToken));
        });

        group.MapPost("/{caseId:guid}/release", async (Guid caseId, ReleaseCaseRequest request, ConsensusFlowDbContext db, IWorkflowEventBus eventBus, CancellationToken cancellationToken) =>
        {
            var entity = await db.Cases.Include(x => x.Participants).Include(x => x.Topics).Include(x => x.DiscussionGroup).FirstOrDefaultAsync(x => x.Id == caseId, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            if (entity.Status != CaseStatus.Draft)
            {
                return Results.BadRequest(new { message = "Only draft cases can be released." });
            }

            if (entity.Participants.Count == 0)
            {
                return Results.BadRequest(new { message = "Assign participants before release." });
            }

            entity.Status = CaseStatus.Released;
            entity.ReleasedAtUtc = DateTimeOffset.UtcNow;
            entity.DiscussionGroup = new DiscussionGroup
            {
                Id = Guid.NewGuid(),
                CaseId = entity.Id,
                Provider = "MockZoomBot",
                Name = $"#pending-{entity.CaseNumber.ToLowerInvariant()}",
                Status = DiscussionGroupStatus.PendingProvisioning,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };

            db.AddCaseAudit(entity.Id, "case.released", AuditActorType.User, request.RequestedBy, $"發起案件 {entity.CaseNumber} 並排入建群流程");
            await db.SaveChangesAsync(cancellationToken);
            await eventBus.PublishAsync(new CaseReleasedIntegrationRequested(entity.Id), cancellationToken);

            var detail = await LoadCaseDetail(db, entity.Id, cancellationToken);
            return Results.Accepted($"/api/cases/{entity.Id}", await MapDetail(db, detail!, cancellationToken));
        });

        group.MapPost("/{caseId:guid}/void", async (Guid caseId, VoidCaseRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var entity = await db.Cases.FirstOrDefaultAsync(x => x.Id == caseId, cancellationToken);
            if (entity is null)
                return Results.NotFound();

            if (entity.Status is CaseStatus.Closed or CaseStatus.Archived or CaseStatus.Voided)
                return Results.BadRequest(new { message = "已結案、封存或已作廢的案件無法作廢。" });

            entity.Status = CaseStatus.Voided;
            db.AddCaseAudit(entity.Id, "case.voided", AuditActorType.User, request.RequestedBy, $"作廢案件 {entity.CaseNumber}，原因：{request.Reason}");
            await db.SaveChangesAsync(cancellationToken);

            var detail = await LoadCaseDetail(db, entity.Id, cancellationToken);
            return Results.Ok(await MapDetail(db, detail!, cancellationToken));
        });

        group.MapPost("/{caseId:guid}/topics/{topicId:guid}/confirm", async (Guid caseId, Guid topicId, ConfirmTopicRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var entity = await db.Cases.Include(x => x.Topics).FirstOrDefaultAsync(x => x.Id == caseId, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            var topic = entity.Topics.FirstOrDefault(x => x.Id == topicId);
            if (topic is null)
            {
                return Results.NotFound();
            }

            topic.Status = CaseTopicStatus.Confirmed;
            topic.LastSummary = request.Summary.Trim();
            topic.ConfirmationSource = request.Source;
            topic.ConfirmedBy = request.ConfirmedBy.Trim();
            topic.ConfirmedAtUtc = DateTimeOffset.UtcNow;
            entity.Status = CaseWorkflow.ResolveProgressStatus(entity.Topics, hasConflicts: false);
            db.AddCaseAudit(caseId, "case.topic.confirmed", AuditActorType.User, request.ConfirmedBy, $"確認議題 {topic.Name}");
            await db.SaveChangesAsync(cancellationToken);

            var detail = await LoadCaseDetail(db, entity.Id, cancellationToken);
            return Results.Ok(await MapDetail(db, detail!, cancellationToken));
        });

        group.MapGet("/{caseId:guid}/messages", async (Guid caseId, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var exists = await db.Cases.AnyAsync(x => x.Id == caseId, cancellationToken);
            if (!exists)
            {
                return Results.NotFound();
            }

            var messages = await db.GroupMessages
                .Where(x => x.CaseId == caseId)
                .OrderBy(x => x.SentAtUtc)
                .Select(x => new GroupMessageContract(x.Id, x.ExternalMessageId, x.SenderName, x.SenderDepartment, x.Content, x.TopicCode, x.MessageType, x.IsAiGenerated, x.SentAtUtc))
                .ToListAsync(cancellationToken);

            return Results.Ok(messages);
        });

        group.MapPost("/{caseId:guid}/messages/mock-ingest", async (Guid caseId, MockMessageIngestionRequest request, ConsensusFlowDbContext db, IWorkflowEventBus eventBus, CancellationToken cancellationToken) =>
        {
            var entity = await db.Cases.Include(x => x.Topics).Include(x => x.DiscussionGroup).FirstOrDefaultAsync(x => x.Id == caseId, cancellationToken);
            if (entity is null)
            {
                return Results.NotFound();
            }

            if (entity.DiscussionGroup is null || entity.DiscussionGroup.Status != DiscussionGroupStatus.Active)
            {
                return Results.BadRequest(new { message = "Case discussion group is not active yet." });
            }

            var externalMessageId = string.IsNullOrWhiteSpace(request.ExternalMessageId) ? $"msg_{Guid.NewGuid():N}" : request.ExternalMessageId.Trim();
            var duplicate = await db.GroupMessages.AnyAsync(x => x.CaseId == caseId && x.ExternalMessageId == externalMessageId, cancellationToken);
            if (duplicate)
            {
                return Results.Conflict(new { message = $"Message '{externalMessageId}' already ingested." });
            }

            var topicCode = string.IsNullOrWhiteSpace(request.TopicCode) ? CaseWorkflow.InferTopicCode(request.Content) : request.TopicCode.Trim();
            var message = new GroupMessage
            {
                Id = Guid.NewGuid(),
                CaseId = caseId,
                ExternalMessageId = externalMessageId,
                SenderName = request.SenderName.Trim(),
                SenderDepartment = request.SenderDepartment?.Trim(),
                Content = request.Content.Trim(),
                TopicCode = string.IsNullOrWhiteSpace(topicCode) ? null : topicCode,
                MessageType = MessageType.Human,
                IsAiGenerated = false,
                SentAtUtc = request.SentAtUtc ?? DateTimeOffset.UtcNow,
                IngestedAtUtc = DateTimeOffset.UtcNow
            };

            db.GroupMessages.Add(message);
            if (!string.IsNullOrWhiteSpace(message.TopicCode))
            {
                var topic = entity.Topics.FirstOrDefault(x => x.Code == message.TopicCode);
                if (topic is not null && topic.Status == CaseTopicStatus.NotStarted)
                {
                    topic.Status = CaseTopicStatus.InDiscussion;
                }
            }

            entity.Status = CaseStatus.InDiscussion;
            db.AddCaseAudit(caseId, "case.message.ingested", AuditActorType.Integration, request.SenderName, $"收進訊息 {externalMessageId}", new { message.TopicCode });
            await db.SaveChangesAsync(cancellationToken);
            await eventBus.PublishAsync(new CaseMessageIngested(caseId, message.Id), cancellationToken);

            return Results.Created($"/api/cases/{caseId}/messages", new GroupMessageContract(message.Id, message.ExternalMessageId, message.SenderName, message.SenderDepartment, message.Content, message.TopicCode, message.MessageType, message.IsAiGenerated, message.SentAtUtc));
        });

        return app;
    }

    private static CaseParticipant MapParticipant(Guid caseId, CaseParticipantInput input) => new()
    {
        Id = Guid.NewGuid(),
        CaseId = caseId,
        Name = input.Name.Trim(),
        Department = input.Department.Trim(),
        RoleTitle = input.RoleTitle.Trim(),
        Responsibility = input.Responsibility.Trim(),
        ParticipantRole = input.ParticipantRole,
        JoinStatus = input.JoinStatus
    };

    private static string ResolveFieldValue(string key, CreateCaseRequest request, IReadOnlyDictionary<string, string> additionalFieldValues) => key.ToLowerInvariant() switch
    {
        "part-number" => request.PartNumber.Trim(),
        "requesting-department" => request.RequestingDepartment.Trim(),
        "background" => request.Background.Trim(),
        "due-date" => request.DueDate.ToString("yyyy-MM-dd"),
        "project-code" => request.ProjectCode?.Trim() ?? string.Empty,
        "priority" => request.Priority.ToString(),
        _ => additionalFieldValues.TryGetValue(key, out var value) ? value : string.Empty
    };

    private static string ResolveFieldValue(string key, UpdateCaseDraftRequest request, IReadOnlyDictionary<string, string> additionalFieldValues) => key.ToLowerInvariant() switch
    {
        "part-number" => request.PartNumber.Trim(),
        "requesting-department" => request.RequestingDepartment.Trim(),
        "background" => request.Background.Trim(),
        "due-date" => request.DueDate.ToString("yyyy-MM-dd"),
        "project-code" => request.ProjectCode?.Trim() ?? string.Empty,
        "priority" => request.Priority.ToString(),
        _ => additionalFieldValues.TryGetValue(key, out var value) ? value : string.Empty
    };

    private static async Task<ConsensusCase?> LoadCaseDetail(ConsensusFlowDbContext db, Guid caseId, CancellationToken cancellationToken) =>
        await db.Cases
            .Include(x => x.FieldValues.OrderBy(v => v.SortOrder))
            .Include(x => x.Participants)
            .Include(x => x.Topics.OrderBy(t => t.SortOrder))
                .ThenInclude(t => t.Owners)
            .Include(x => x.DiscussionGroup)
            .Include(x => x.AiEvaluations.OrderByDescending(e => e.ExecutedAtUtc))
            .Include(x => x.WriteBackRecords)
            .FirstOrDefaultAsync(x => x.Id == caseId, cancellationToken);

    private static CaseSummaryContract MapSummary(ConsensusCase entity) => new(
        entity.Id,
        entity.CaseNumber,
        entity.Title,
        entity.PartNumber,
        entity.RequestingDepartment,
        entity.Status,
        entity.Priority,
        entity.DueDate,
        entity.Topics.Count,
        entity.Topics.Count(x => x.Status == CaseTopicStatus.Confirmed),
        entity.DiscussionGroup?.Name,
        entity.Status == CaseStatus.ReadyToClose);

    private static async Task<CaseDetailContract> MapDetail(ConsensusFlowDbContext db, ConsensusCase entity, CancellationToken cancellationToken)
    {
        var latestSummary = await db.AiEvaluations
            .Where(x => x.CaseId == entity.Id)
            .OrderByDescending(x => x.ExecutedAtUtc)
            .Select(x => x.Summary)
            .FirstOrDefaultAsync(cancellationToken);

        return new CaseDetailContract(
            entity.Id,
            entity.CaseNumber,
            entity.Title,
            entity.PartNumber,
            entity.RequestingDepartment,
            entity.Background,
            entity.InitiatorName,
            entity.ProjectCode,
            entity.TemplateCode,
            entity.TemplateVersionLabel,
            entity.Status,
            entity.Priority,
            entity.DueDate,
            entity.CreatedAtUtc,
            entity.ReleasedAtUtc,
            entity.ClosedAtUtc,
            entity.ArchivedAtUtc,
            entity.FieldValues.OrderBy(x => x.SortOrder).Select(x => new CaseFieldValueContract(x.FieldKey, x.FieldLabel, x.Value, x.SortOrder)).ToList(),
            entity.Participants.OrderBy(x => x.Name).Select(x => new CaseParticipantContract(x.Id, x.Name, x.Department, x.RoleTitle, x.Responsibility, x.ParticipantRole, x.JoinStatus)).ToList(),
            entity.Topics.OrderBy(x => x.SortOrder).Select(x => new CaseTopicContract(x.Id, x.Code, x.Name, x.Description, x.OwnerDepartmentHint, x.IsRequired, x.SortOrder, x.Status, x.LastSummary, x.LastConfidence, x.ConfirmationSource, x.ConfirmedBy, x.ConfirmedAtUtc, x.Owners.Select(o => new CaseTopicOwnerContract(o.EmployeeId, o.Name, o.Department)).ToList())).ToList(),
            entity.DiscussionGroup is null ? null : new DiscussionGroupContract(entity.DiscussionGroup.Id, entity.DiscussionGroup.Provider, entity.DiscussionGroup.Name, entity.DiscussionGroup.ExternalGroupId, entity.DiscussionGroup.Status, entity.DiscussionGroup.CreatedAtUtc, entity.DiscussionGroup.ActivatedAtUtc, entity.DiscussionGroup.DissolvedAtUtc),
            latestSummary,
            entity.Status == CaseStatus.ReadyToClose,
            entity.WriteBackRecords.Any(x => x.Status == Modules.Closure.WriteBackStatus.Succeeded));
    }
}
