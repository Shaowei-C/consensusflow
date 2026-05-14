namespace ConsensusFlow.Portal.Models.ViewModels;

// ─── Health ───────────────────────────────────────────────────

public sealed record HealthResponse(string Name, DateTimeOffset UtcNow, int Templates, int Cases);

// ─── Templates ────────────────────────────────────────────────

public sealed record TemplateFieldContract(Guid Id, string Key, string Label, string FieldType, bool IsRequired, int SortOrder, IReadOnlyCollection<string> Options);
public sealed record TemplateTopicContract(Guid Id, string Code, string Name, string Description, string OwnerDepartmentHint, string CompletionCriteria, bool IsRequired, int SortOrder, Guid? WorkflowTemplateId, string? WorkflowJson, string? AiInstructions, string? TriggersJson);
public sealed record TemplateVersionContract(Guid Id, int VersionNumber, string Status, string Notes, string OutputDefinitionJson, string WorkflowJson, Guid? DefaultWorkflowTemplateId, DateTimeOffset CreatedAtUtc, IReadOnlyCollection<TemplateFieldContract> Fields, IReadOnlyCollection<TemplateTopicContract> Topics);
public sealed record TemplateSummaryContract(Guid Id, string Code, string Name, string Description, string DefaultOutputTarget, bool IsActive, int VersionCount, TemplateVersionContract? CurrentVersion);

public sealed record WorkflowTemplateContract(Guid Id, string Name, string WorkflowJson, bool IsActive, DateTimeOffset CreatedAtUtc);

// ─── Cases ────────────────────────────────────────────────────

public sealed record CaseSummaryContract(Guid Id, string CaseNumber, string Title, string Status, string Priority, DateOnly DueDate, int TopicCount, int ConfirmedTopicCount, string? DiscussionGroupName, bool ReadyToClose);

public sealed record CaseFieldValueContract(string Key, string Label, string Value, int SortOrder);
public sealed record CaseParticipantContract(Guid Id, string Name, string Department, string RoleTitle, string Responsibility, string ParticipantRole, string JoinStatus);
public sealed record CaseTopicOwnerContract(string EmployeeId, string Name, string Department);
public sealed record CaseTopicContract(Guid Id, string Code, string Name, string Description, string OwnerDepartmentHint, bool IsRequired, int SortOrder, string Status, string? LastSummary, decimal? LastConfidence, string? ConfirmationSource, string? ConfirmedBy, DateTimeOffset? ConfirmedAtUtc, IReadOnlyCollection<CaseTopicOwnerContract> Owners);
public sealed record DiscussionGroupContract(Guid Id, string Provider, string Name, string? ExternalGroupId, string Status, DateTimeOffset CreatedAtUtc, DateTimeOffset? ActivatedAtUtc, DateTimeOffset? DissolvedAtUtc);
public sealed record GroupMessageContract(Guid Id, string ExternalMessageId, string SenderName, string? SenderDepartment, string Content, string? TopicCode, string MessageType, bool IsAiGenerated, DateTimeOffset SentAtUtc);

public sealed record CaseDetailContract(
    Guid Id, string CaseNumber, string Title, string InitiatorName, string? ProjectCode,
    string TemplateCode, string TemplateVersionLabel,
    string Status, string Priority, DateOnly DueDate,
    DateTimeOffset CreatedAtUtc, DateTimeOffset? ReleasedAtUtc, DateTimeOffset? ClosedAtUtc, DateTimeOffset? ArchivedAtUtc,
    IReadOnlyCollection<CaseFieldValueContract> FieldValues,
    IReadOnlyCollection<CaseParticipantContract> Participants,
    IReadOnlyCollection<CaseTopicContract> Topics,
    DiscussionGroupContract? DiscussionGroup,
    string? LatestAiSummary,
    bool ReadyToClose,
    bool HasSuccessfulWriteBack);

// ─── AI ───────────────────────────────────────────────────────

public sealed record AiTopicResultContract(string TopicCode, string TopicName, string Verdict, string Reasoning, decimal Confidence);
public sealed record AiEvaluationContract(Guid Id, Guid CaseId, string RequestedBy, string Summary, decimal ReadinessScore, bool IsReadyToClose, DateTimeOffset ExecutedAtUtc, IReadOnlyCollection<AiTopicResultContract> TopicResults);

// ─── Closure ──────────────────────────────────────────────────

public sealed record FinalOutputDraftContract(Guid Id, Guid CaseId, string Summary, string TopicConclusionsJson, string Risks, string TargetSystem, string DocumentNumber, string StructuredPayloadJson, bool IsApproved, string? ReviewedBy, DateTimeOffset GeneratedAtUtc, DateTimeOffset? ReviewedAtUtc);
public sealed record WriteBackRecordContract(Guid Id, string TargetSystem, string DocumentNumber, string Status, string? CorrelationId, DateTimeOffset RequestedAtUtc, DateTimeOffset? CompletedAtUtc);

// ─── Template AI ──────────────────────────────────────────────

public sealed record AiChatMessageContract(string Role, string Content);
public sealed record TemplateDraftFieldContract(string Key, string Label, int FieldType, bool IsRequired, int SortOrder);
public sealed record TemplateDraftTopicContract(string Code, string Name, string Description, string OwnerDepartmentHint, bool IsRequired, int SortOrder);
public sealed record TemplateDraftDataContract(string Code, string Name, string Description, string DefaultOutputTarget, IReadOnlyList<TemplateDraftFieldContract> Fields, IReadOnlyList<TemplateDraftTopicContract> Topics);
public sealed record TemplateDraftResponseContract(string Reply, TemplateDraftDataContract? Draft);

// ─── Integrations ─────────────────────────────────────────────

public sealed record IntegrationsStatusResponse(string BotService, string WriteBackService, string Status);
