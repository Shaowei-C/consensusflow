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
    public string PartNumber { get; set; } = string.Empty;
    public string RequestingDepartment { get; set; } = string.Empty;
    public string Background { get; set; } = string.Empty;
    public string DueDate { get; set; } = string.Empty;
    public string InitiatorName { get; set; } = string.Empty;
    public string? ProjectCode { get; set; }
    public string Priority { get; set; } = "Normal";
    public string? Title { get; set; }
}

// ─── Templates ────────────────────────────────────────────────

public sealed class TemplatesIndexViewModel
{
    public IReadOnlyList<TemplateSummaryContract> Templates { get; set; } = [];
    public TemplateSummaryContract? Selected { get; set; }
}

public sealed class CreateTemplateViewModel
{
    public CreateTemplateFormModel Form { get; set; } = new();
}

public sealed class CreateTemplateFormModel
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DefaultOutputTarget { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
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
}

public sealed class CreateTemplateTopicInput
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string OwnerDepartmentHint { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public int SortOrder { get; set; }
}

// ─── Integrations ─────────────────────────────────────────────

public sealed class IntegrationsIndexViewModel
{
    public IntegrationsStatusResponse? Status { get; set; }
}
