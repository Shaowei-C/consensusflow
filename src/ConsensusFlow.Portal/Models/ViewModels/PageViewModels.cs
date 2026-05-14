namespace ConsensusFlow.Portal.Models.ViewModels;

// ─── Home ─────────────────────────────────────────────────────

public sealed class DashboardViewModel
{
    public HealthResponse? Health { get; set; }
    public IReadOnlyList<CaseSummaryContract> RecentCases { get; set; } = [];
}

// ─── Cases ────────────────────────────────────────────────────

public sealed class CasesIndexViewModel
{
    public IReadOnlyList<CaseSummaryContract> Cases { get; set; } = [];
}

public sealed class CaseDetailViewModel
{
    public CaseDetailContract? Case { get; set; }
    public IReadOnlyList<GroupMessageContract> RecentMessages { get; set; } = [];
    public AiEvaluationContract? LatestAiEvaluation { get; set; }
}

public sealed class CaseTopicsViewModel
{
    public CaseDetailContract? Case { get; set; }
}

public sealed class CaseTimelineViewModel
{
    public CaseDetailContract? Case { get; set; }
    public IReadOnlyList<GroupMessageContract> Messages { get; set; } = [];
}

public sealed class CaseAiCheckViewModel
{
    public CaseDetailContract? Case { get; set; }
    public AiEvaluationContract? LatestEvaluation { get; set; }
}

public sealed class CaseFinalOutputViewModel
{
    public CaseDetailContract? Case { get; set; }
    public FinalOutputDraftContract? Draft { get; set; }
}

// ─── Create ───────────────────────────────────────────────────

public sealed class CreateCaseViewModel
{
    public IReadOnlyList<TemplateSummaryContract> Templates { get; set; } = [];
    public CreateCaseFormModel Form { get; set; } = new();
}

public sealed class CreateCaseFormModel
{
    public Guid TemplateVersionId { get; set; }
    public string InitiatorName { get; set; } = "測試使用者";
    public string InitiatorId { get; set; } = "T001";
    public string DueDate { get; set; } = DateTime.Today.AddDays(30).ToString("yyyy-MM-dd");
    public string Priority { get; set; } = "Normal";
    /// <summary>範本自訂欄位值，key = TemplateField.Key</summary>
    public Dictionary<string, string> FieldValues { get; set; } = new();
    public List<CreateCaseTopicOwnerInput> TopicOwners { get; set; } = [];
    public List<CreateCaseParticipantInput> Participants { get; set; } = [];
}

public sealed class CreateCaseTopicOwnerInput
{
    public string TopicCode { get; set; } = string.Empty;
    public string EmployeeId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
}

public sealed class CreateCaseParticipantInput
{
    public string EmployeeId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string RoleTitle { get; set; } = string.Empty;
    public string Responsibility { get; set; } = string.Empty;
    /// <summary>Responder / FYI</summary>
    public string ParticipantRole { get; set; } = "Responder";
}

// ─── Templates ────────────────────────────────────────────────

public sealed class TemplatesIndexViewModel
{
    /// <summary>目前頁的範本（已篩選、已分頁）</summary>
    public IReadOnlyList<TemplateSummaryContract> Templates { get; set; } = [];
    public TemplateSummaryContract? Selected { get; set; }

    // 篩選狀態（回傳給 View 以保持 UI 狀態）
    public string Filter { get; set; } = "all";   // all / active / inactive
    public string Search { get; set; } = string.Empty;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }

    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPrev => Page > 1;
    public bool HasNext => Page < TotalPages;
}

public sealed class CreateTemplateViewModel
{
    public CreateTemplateFormModel Form { get; set; } = new();
    public IReadOnlyList<WorkflowTemplateContract> WorkflowTemplates { get; set; } = [];
}

public sealed class CreateTemplateFormModel
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? DefaultOutputTarget { get; set; }
    public string? Notes { get; set; }
    public Guid? DefaultWorkflowTemplateId { get; set; }
    public List<CreateTemplateFieldInput> Fields { get; set; } = [];
    public List<CreateTemplateTopicInput> Topics { get; set; } = [];
}

public sealed class CreateTemplateFieldInput
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int FieldType { get; set; }
    public bool IsRequired { get; set; }
    public int SortOrder { get; set; }
    /// <summary>下拉選項，逗號分隔（FieldType=3 時使用）</summary>
    public string? OptionsRaw { get; set; }
}

public sealed class CreateTemplateTopicInput
{
    public Guid? Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? OwnerDepartmentHint { get; set; }
    public string? CompletionCriteria { get; set; }
    public bool IsRequired { get; set; }
    public int SortOrder { get; set; }
    public Guid? WorkflowTemplateId { get; set; }
    public string? AiInstructions { get; set; }
    public string? TriggersJson { get; set; }
}

public sealed class TemplateVersionsViewModel
{
    public Guid TemplateId { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public IReadOnlyList<TemplateVersionContract> Versions { get; set; } = [];
}

public sealed class EditTemplateViewModel
{
    public Guid TemplateId { get; set; }
    public Guid CurrentVersionId { get; set; }
    public string FlowDesignerBaseUrl { get; set; } = "http://localhost:5173";
    public string FlowDesignerApiBaseUrl { get; set; } = "http://localhost:5123";
    public EditTemplateFormModel Form { get; set; } = new();
    public IReadOnlyList<WorkflowTemplateContract> WorkflowTemplates { get; set; } = [];
}

public sealed class EditTemplateFormModel
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? DefaultOutputTarget { get; set; }
    public string? Notes { get; set; }
    public Guid? DefaultWorkflowTemplateId { get; set; }
    /// <summary>EditInPlace 或 NewVersion</summary>
    public string SaveMode { get; set; } = "EditInPlace";
    public List<CreateTemplateFieldInput> Fields { get; set; } = [];
    public List<CreateTemplateTopicInput> Topics { get; set; } = [];
}

public sealed class AiDraftProxyRequest
{
    public IReadOnlyList<AiChatMessageContract> Messages { get; set; } = [];
}

// ─── Integrations ─────────────────────────────────────────────

public sealed class IntegrationsIndexViewModel
{
    public IntegrationsStatusResponse? Status { get; set; }
}
