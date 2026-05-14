using System.Text.Json;
using ConsensusFlow.Api.Infrastructure.Persistence;
using ConsensusFlow.Api.Modules.Audit;
using Microsoft.EntityFrameworkCore;

namespace ConsensusFlow.Api.Modules.Templates;

public enum TemplateFieldType
{
    Text,
    Multiline,
    Date,
    Select,
    Number
}

public enum TemplateVersionStatus
{
    Draft,
    Published
}

public sealed class FormTemplate
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DefaultOutputTarget { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public ICollection<TemplateVersion> Versions { get; set; } = new List<TemplateVersion>();
}

public sealed class TemplateVersion
{
    public Guid Id { get; set; }
    public Guid FormTemplateId { get; set; }
    public int VersionNumber { get; set; }
    public TemplateVersionStatus Status { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string OutputDefinitionJson { get; set; } = string.Empty;
    public string WorkflowJson { get; set; } = string.Empty;
    public string SubjectTemplate { get; set; } = string.Empty;
    public string SubjectVariablesJson { get; set; } = string.Empty;
    public Guid? DefaultWorkflowTemplateId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public FormTemplate? FormTemplate { get; set; }
    public ICollection<TemplateField> Fields { get; set; } = new List<TemplateField>();
    public ICollection<TemplateTopic> Topics { get; set; } = new List<TemplateTopic>();
}

public sealed class TemplateField
{
    public Guid Id { get; set; }
    public Guid TemplateVersionId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public TemplateFieldType FieldType { get; set; }
    public bool IsRequired { get; set; }
    public int SortOrder { get; set; }
    public string? OptionsJson { get; set; }
    public TemplateVersion? TemplateVersion { get; set; }
}

public sealed class WorkflowTemplate
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string WorkflowJson { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}

public sealed class TemplateTopic
{
    public Guid Id { get; set; }
    public Guid TemplateVersionId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string OwnerDepartmentHint { get; set; } = string.Empty;
    public string CompletionCriteria { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public int SortOrder { get; set; }
    
    // Workflow Integration
    public Guid? WorkflowTemplateId { get; set; }
    public string? WorkflowJson { get; set; }
    
    // AI & Automation
    public string? AiInstructions { get; set; }
    public string? TriggersJson { get; set; }
    
    public TemplateVersion? TemplateVersion { get; set; }
}

public sealed record TemplateFieldContract(Guid Id, string Key, string Label, TemplateFieldType FieldType, bool IsRequired, int SortOrder, IReadOnlyCollection<string> Options);
public sealed record TemplateTopicContract(Guid Id, string Code, string Name, string Description, string OwnerDepartmentHint, string CompletionCriteria, bool IsRequired, int SortOrder, Guid? WorkflowTemplateId, string? WorkflowJson, string? AiInstructions, string? TriggersJson);
public sealed record TemplateVersionContract(Guid Id, int VersionNumber, TemplateVersionStatus Status, string Notes, string OutputDefinitionJson, string WorkflowJson, Guid? DefaultWorkflowTemplateId, string SubjectTemplate, string SubjectVariablesJson, DateTimeOffset CreatedAtUtc, IReadOnlyCollection<TemplateFieldContract> Fields, IReadOnlyCollection<TemplateTopicContract> Topics);
public sealed record TemplateSummaryContract(Guid Id, string Code, string Name, string Description, string DefaultOutputTarget, bool IsActive, int VersionCount, TemplateVersionContract? CurrentVersion);
public sealed record TemplateFieldInput(string Key, string Label, TemplateFieldType FieldType, bool IsRequired, int SortOrder, IReadOnlyCollection<string>? Options);
public sealed record TemplateTopicInput(string Code, string Name, string Description, string OwnerDepartmentHint, string CompletionCriteria, bool IsRequired, int SortOrder, Guid? WorkflowTemplateId, string? WorkflowJson, string? AiInstructions, string? TriggersJson);
public sealed record CreateTemplateRequest(string Code, string Name, string Description, string DefaultOutputTarget, string Notes, string OutputDefinitionJson, string WorkflowJson, Guid? DefaultWorkflowTemplateId, string SubjectTemplate, string SubjectVariablesJson, IReadOnlyCollection<TemplateFieldInput> Fields, IReadOnlyCollection<TemplateTopicInput> Topics);
public sealed record CreateTemplateVersionRequest(string Notes, string OutputDefinitionJson, string WorkflowJson, Guid? DefaultWorkflowTemplateId, string SubjectTemplate, string SubjectVariablesJson, IReadOnlyCollection<TemplateFieldInput> Fields, IReadOnlyCollection<TemplateTopicInput> Topics);
public sealed record PatchTemplateRequest(string Name, string Description, string DefaultOutputTarget);

public sealed record WorkflowTemplateContract(Guid Id, string Name, string WorkflowJson, bool IsActive, DateTimeOffset CreatedAtUtc);
public sealed record CreateWorkflowTemplateRequest(string Name, string WorkflowJson);

public static class TemplateModule
{
    public static IServiceCollection AddTemplatesModule(this IServiceCollection services, IConfiguration configuration)
    {
        var useMock = configuration.GetValue<bool>("ConsensusFlow:AI:UseMock", defaultValue: true);
        if (useMock)
            services.AddSingleton<ITemplateAiService, MockTemplateAiService>();
        else
            services.AddSingleton<ITemplateAiService, HttpTemplateAiService>();
        return services;
    }

    public static IEndpointRouteBuilder MapTemplateEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/templates").WithTags("Templates");
        var workflowGroup = app.MapGroup("/api/workflow-templates").WithTags("Workflow Templates");

        workflowGroup.MapGet("/", async (ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var items = await db.WorkflowTemplates.OrderBy(x => x.Name).ToListAsync(cancellationToken);
            return Results.Ok(items.Select(x => new WorkflowTemplateContract(x.Id, x.Name, x.WorkflowJson, x.IsActive, x.CreatedAtUtc)));
        });

        workflowGroup.MapPost("/", async (CreateWorkflowTemplateRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var wt = new WorkflowTemplate
            {
                Id = Guid.NewGuid(),
                Name = request.Name.Trim(),
                WorkflowJson = request.WorkflowJson.Trim(),
                IsActive = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };
            db.WorkflowTemplates.Add(wt);
            await db.SaveChangesAsync(cancellationToken);
            return Results.Created($"/api/workflow-templates/{wt.Id}", new WorkflowTemplateContract(wt.Id, wt.Name, wt.WorkflowJson, wt.IsActive, wt.CreatedAtUtc));
        });

        group.MapGet("/", async (ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var items = await db.FormTemplates
                .Include(x => x.Versions.OrderByDescending(v => v.VersionNumber))
                    .ThenInclude(x => x.Fields)
                .Include(x => x.Versions.OrderByDescending(v => v.VersionNumber))
                    .ThenInclude(x => x.Topics)
                .OrderBy(x => x.Code)
                .ToListAsync(cancellationToken);

            return Results.Ok(items.Select(MapTemplateSummary));
        });

        group.MapGet("/{templateId:guid}", async (Guid templateId, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var template = await db.FormTemplates
                .Include(x => x.Versions.OrderByDescending(v => v.VersionNumber))
                    .ThenInclude(x => x.Fields)
                .Include(x => x.Versions.OrderByDescending(v => v.VersionNumber))
                    .ThenInclude(x => x.Topics)
                .FirstOrDefaultAsync(x => x.Id == templateId, cancellationToken);

            return template is null ? Results.NotFound() : Results.Ok(MapTemplateSummary(template));
        });

        group.MapPost("/", async (CreateTemplateRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            if (await db.FormTemplates.AnyAsync(x => x.Code == request.Code, cancellationToken))
            {
                return Results.Conflict(new { message = $"Template code '{request.Code}' already exists." });
            }

        var template = new FormTemplate
            {
                Id = Guid.NewGuid(),
                Code = (request.Code ?? "").Trim(),
                Name = (request.Name ?? "").Trim(),
                Description = (request.Description ?? "").Trim(),
                DefaultOutputTarget = (request.DefaultOutputTarget ?? "").Trim(),
                IsActive = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };

            var version = BuildVersion(template.Id, 1, request.Notes, request.OutputDefinitionJson, request.WorkflowJson, request.DefaultWorkflowTemplateId, request.SubjectTemplate, request.SubjectVariablesJson, request.Fields, request.Topics);
            template.Versions.Add(version);
            db.FormTemplates.Add(template);
            db.AddCaseAudit(null, "template.created", AuditActorType.System, "system", $"建立範本 {template.Code}", new { template.Code, version.VersionNumber });
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/api/templates/{template.Id}", MapTemplateSummary(template));
        });

        group.MapPost("/{templateId:guid}/versions", async (Guid templateId, CreateTemplateVersionRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var template = await db.FormTemplates.Include(x => x.Versions).FirstOrDefaultAsync(x => x.Id == templateId, cancellationToken);
            if (template is null)
            {
                return Results.NotFound();
            }

            var nextVersion = (template.Versions.Max(x => (int?)x.VersionNumber) ?? 0) + 1;
            var version = BuildVersion(templateId, nextVersion, request.Notes, request.OutputDefinitionJson, request.WorkflowJson, request.DefaultWorkflowTemplateId, request.SubjectTemplate, request.SubjectVariablesJson, request.Fields, request.Topics);
            template.Versions.Add(version);
            db.AddCaseAudit(null, "template.version.created", AuditActorType.System, "system", $"新增範本版本 {template.Code} v{nextVersion}");
            await db.SaveChangesAsync(cancellationToken);

            return Results.Created($"/api/templates/{templateId}", new { templateId, versionId = version.Id, version = nextVersion });
        });

        // PUT /api/templates/{templateId}/versions/{versionId} — 原地替換版本內容（版本號不變）
        group.MapPut("/{templateId:guid}/versions/{versionId:guid}", async (Guid templateId, Guid versionId, CreateTemplateVersionRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var version = await db.TemplateVersions
                .FirstOrDefaultAsync(x => x.Id == versionId && x.FormTemplateId == templateId, cancellationToken);
            if (version is null)
            {
                return Results.NotFound();
            }

            // ExecuteDeleteAsync 直接打 SQL，繞過 change tracker 避免 concurrency 衝突
            await db.TemplateFields.Where(f => f.TemplateVersionId == versionId).ExecuteDeleteAsync(cancellationToken);
            await db.TemplateTopics.Where(t => t.TemplateVersionId == versionId).ExecuteDeleteAsync(cancellationToken);

            version.Notes = (request.Notes ?? "").Trim();
            version.OutputDefinitionJson = (request.OutputDefinitionJson ?? "{}").Trim();
            version.WorkflowJson = (request.WorkflowJson ?? "{\"nodes\":[],\"edges\":[]}").Trim();
            version.DefaultWorkflowTemplateId = request.DefaultWorkflowTemplateId;
            version.SubjectTemplate = (request.SubjectTemplate ?? "").Trim();
            version.SubjectVariablesJson = (request.SubjectVariablesJson ?? "{}").Trim();

            int fieldOrder = 0;
            foreach (var f in request.Fields.OrderBy(x => x.SortOrder))
            {
                fieldOrder++;
                db.TemplateFields.Add(new TemplateField
                {
                    Id = Guid.NewGuid(),
                    TemplateVersionId = versionId,
                    Key = (f.Key ?? "").Trim(),
                    Label = (f.Label ?? "").Trim(),
                    FieldType = f.FieldType,
                    IsRequired = f.IsRequired,
                    SortOrder = f.SortOrder > 0 ? f.SortOrder : fieldOrder,
                    OptionsJson = f.Options is null ? null : System.Text.Json.JsonSerializer.Serialize(f.Options)
                });
            }

            int topicOrder = 0;
            foreach (var t in request.Topics.OrderBy(x => x.SortOrder))
            {
                topicOrder++;
                db.TemplateTopics.Add(new TemplateTopic
                {
                    Id = Guid.NewGuid(),
                    TemplateVersionId = versionId,
                    Code = t.Code.Trim(),
                    Name = t.Name.Trim(),
                    Description = t.Description.Trim(),
                    OwnerDepartmentHint = t.OwnerDepartmentHint.Trim(),
                    CompletionCriteria = t.CompletionCriteria.Trim(),
                    IsRequired = t.IsRequired,
                    SortOrder = t.SortOrder > 0 ? t.SortOrder : topicOrder,
                    WorkflowTemplateId = t.WorkflowTemplateId,
                    WorkflowJson = t.WorkflowJson,
                    AiInstructions = t.AiInstructions,
                    TriggersJson = t.TriggersJson
                });
            }

            db.AddCaseAudit(null, "template.version.updated", AuditActorType.System, "system", $"原地更新範本版本 v{version.VersionNumber}");
            await db.SaveChangesAsync(cancellationToken);

            return Results.NoContent();
        });

        // PATCH /api/templates/{templateId} — 更新基本資訊（不動版本）
        group.MapPatch("/{templateId:guid}", async (Guid templateId, PatchTemplateRequest request, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var template = await db.FormTemplates.FirstOrDefaultAsync(x => x.Id == templateId, cancellationToken);
            if (template is null)
            {
                return Results.NotFound();
            }

            template.Name = request.Name.Trim();
            template.Description = request.Description.Trim();
            template.DefaultOutputTarget = request.DefaultOutputTarget.Trim();
            db.AddCaseAudit(null, "template.updated", AuditActorType.System, "system", $"更新範本基本資訊 {template.Code}");
            await db.SaveChangesAsync(cancellationToken);

            return Results.NoContent();
        });

        // DELETE /api/templates/{templateId} — 軟刪除（IsActive = false）
        group.MapDelete("/{templateId:guid}", async (Guid templateId, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var template = await db.FormTemplates.FirstOrDefaultAsync(x => x.Id == templateId, cancellationToken);
            if (template is null)
            {
                return Results.NotFound();
            }

            template.IsActive = false;
            db.AddCaseAudit(null, "template.deactivated", AuditActorType.System, "system", $"停用範本 {template.Code}");
            await db.SaveChangesAsync(cancellationToken);

            return Results.NoContent();
        });

        // GET /api/templates/{templateId}/versions — 所有版本（含 Fields/Topics）
        group.MapGet("/{templateId:guid}/versions", async (Guid templateId, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var exists = await db.FormTemplates.AnyAsync(x => x.Id == templateId, cancellationToken);
            if (!exists) return Results.NotFound();

            var versions = await db.TemplateVersions
                .Include(x => x.Fields)
                .Include(x => x.Topics)
                .Where(x => x.FormTemplateId == templateId)
                .OrderByDescending(x => x.VersionNumber)
                .ToListAsync(cancellationToken);

            return Results.Ok(versions.Select(MapVersion));
        });

        // POST /api/templates/ai/draft — AI 生成範本草稿（多輪對話）
        group.MapPost("/ai/draft", async (TemplateDraftRequest request, ITemplateAiService aiService, CancellationToken cancellationToken) =>
        {
            if (request.Messages is null || request.Messages.Count == 0)
                return Results.BadRequest(new { message = "messages 不可為空" });

            try
            {
                var result = await aiService.GenerateDraftAsync(request.Messages, cancellationToken);
                return Results.Ok(result);
            }
            catch (Exception ex)
            {
                return Results.Problem(title: "AI 服務錯誤", detail: ex.Message, statusCode: 500);
            }
        });

        group.MapGet("/{templateId:guid}/versions/{versionId:guid}", async (Guid templateId, Guid versionId, ConsensusFlowDbContext db, CancellationToken cancellationToken) =>
        {
            var version = await db.TemplateVersions
                .Include(x => x.Fields)
                .Include(x => x.Topics)
                .FirstOrDefaultAsync(x => x.FormTemplateId == templateId && x.Id == versionId, cancellationToken);

            return version is null ? Results.NotFound() : Results.Ok(MapVersion(version));
        });

        return app;
    }

    private static TemplateVersion BuildVersion(Guid templateId, int versionNumber, string notes, string outputDefinitionJson, string workflowJson, Guid? defaultWorkflowTemplateId, string subjectTemplate, string subjectVariablesJson, IReadOnlyCollection<TemplateFieldInput> fields, IReadOnlyCollection<TemplateTopicInput> topics)
    {
        var version = new TemplateVersion
        {
            Id = Guid.NewGuid(),
            FormTemplateId = templateId,
            VersionNumber = versionNumber,
            Status = TemplateVersionStatus.Published,
            Notes = (notes ?? "").Trim(),
            OutputDefinitionJson = outputDefinitionJson,
            WorkflowJson = string.IsNullOrWhiteSpace(workflowJson) ? "{\"nodes\":[],\"edges\":[]}" : workflowJson.Trim(),
            DefaultWorkflowTemplateId = defaultWorkflowTemplateId,
            SubjectTemplate = subjectTemplate?.Trim() ?? "",
            SubjectVariablesJson = subjectVariablesJson?.Trim() ?? "",
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        foreach (var field in fields.OrderBy(x => x.SortOrder))
        {
            version.Fields.Add(new TemplateField
            {
                Id = Guid.NewGuid(),
                TemplateVersionId = version.Id,
                Key = field.Key.Trim(),
                Label = field.Label.Trim(),
                FieldType = field.FieldType,
                IsRequired = field.IsRequired,
                SortOrder = field.SortOrder,
                OptionsJson = field.Options is null ? null : JsonSerializer.Serialize(field.Options)
            });
        }

        foreach (var topic in topics.OrderBy(x => x.SortOrder))
        {
            version.Topics.Add(new TemplateTopic
            {
                Id = Guid.NewGuid(),
                TemplateVersionId = version.Id,
                Code = topic.Code.Trim(),
                Name = topic.Name.Trim(),
                Description = topic.Description.Trim(),
                OwnerDepartmentHint = topic.OwnerDepartmentHint.Trim(),
                CompletionCriteria = topic.CompletionCriteria.Trim(),
                IsRequired = topic.IsRequired,
                SortOrder = topic.SortOrder,
                WorkflowTemplateId = topic.WorkflowTemplateId,
                WorkflowJson = topic.WorkflowJson,
                AiInstructions = topic.AiInstructions,
                TriggersJson = topic.TriggersJson
            });
        }

        return version;
    }

    private static TemplateSummaryContract MapTemplateSummary(FormTemplate template)
    {
        var currentVersion = template.Versions.OrderByDescending(x => x.VersionNumber).FirstOrDefault();
        return new TemplateSummaryContract(
            template.Id,
            template.Code,
            template.Name,
            template.Description,
            template.DefaultOutputTarget,
            template.IsActive,
            template.Versions.Count,
            currentVersion is null ? null : MapVersion(currentVersion));
    }

    private static TemplateVersionContract MapVersion(TemplateVersion version) =>
        new(
            version.Id,
            version.VersionNumber,
            version.Status,
            version.Notes,
            version.OutputDefinitionJson,
            version.WorkflowJson,
            version.DefaultWorkflowTemplateId,
            version.SubjectTemplate,
            version.SubjectVariablesJson,
            version.CreatedAtUtc,
            version.Fields.OrderBy(x => x.SortOrder).Select(field => new TemplateFieldContract(
                field.Id,
                field.Key,
                field.Label,
                field.FieldType,
                field.IsRequired,
                field.SortOrder,
                field.OptionsJson is null ? Array.Empty<string>() : JsonSerializer.Deserialize<IReadOnlyCollection<string>>(field.OptionsJson) ?? Array.Empty<string>())).ToList(),
            version.Topics.OrderBy(x => x.SortOrder).Select(topic => new TemplateTopicContract(
                topic.Id,
                topic.Code,
                topic.Name,
                topic.Description,
                topic.OwnerDepartmentHint,
                topic.CompletionCriteria,
                topic.IsRequired,
                topic.SortOrder,
                topic.WorkflowTemplateId,
                topic.WorkflowJson,
                topic.AiInstructions,
                topic.TriggersJson)).ToList());
}
