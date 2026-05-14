using System.Net.Http.Json;
using System.Text.Json;
using ConsensusFlow.Portal.Models.ViewModels;
using CoreUtil;
using Microsoft.AspNetCore.Mvc;

namespace ConsensusFlow.Portal.Controllers;

[Auth2(checkPrivilege: false)]
[Route("templates")]
public class TemplatesController(IHttpClientFactory httpClientFactory, IConfiguration configuration) : Controller
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private HttpClient Api => httpClientFactory.CreateClient("ApiClient");
    private string FlowDesignerBaseUrl => configuration["FlowDesigner:BaseUrl"] ?? "http://localhost:5173";
    private string FlowDesignerApiBaseUrl => configuration["ApiClient:BaseUrl"] ?? "http://localhost:5123";

    // API 回傳的 FieldType 是字串（enum），對應回整數供表單使用
    private static int MapFieldTypeToInt(string fieldType) => fieldType switch
    {
        "Text" => 0,
        "Multiline" => 1,
        "Date" => 2,
        "Select" => 3,
        "Number" => 4,
        _ => 0
    };

    private static string[]? ParseOptions(string? raw) =>
        string.IsNullOrWhiteSpace(raw)
            ? null
            : raw.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();

    private async Task<List<WorkflowTemplateContract>> FetchWorkflowTemplatesAsync()
    {
        try { return await Api.GetFromJsonAsync<List<WorkflowTemplateContract>>("/api/workflow-templates", JsonOpts) ?? []; }
        catch { return []; }
    }

    // GET /templates/{id}/versions
    [HttpGet("{id:guid}/versions")]
    public async Task<IActionResult> Versions(Guid id)
    {
        var vm = new TemplateVersionsViewModel { TemplateId = id };
        try
        {
            var template = await Api.GetFromJsonAsync<TemplateSummaryContract>($"/api/templates/{id}", JsonOpts);
            vm.TemplateName = template?.Name ?? string.Empty;
            vm.Versions = await Api.GetFromJsonAsync<List<TemplateVersionContract>>($"/api/templates/{id}/versions", JsonOpts) ?? [];
        }
        catch { }
        return View(vm);
    }

    // POST /templates/ai-draft — proxy 到 API，讓 Portal JS 可呼叫
    [HttpPost("ai-draft")]
    public async Task<IActionResult> AiDraft([FromBody] AiDraftProxyRequest request)
    {
        try
        {
            var resp = await Api.PostAsJsonAsync("/api/templates/ai/draft", new { messages = request.Messages }, JsonOpts);
            var body = await resp.Content.ReadAsStringAsync();
            return Content(body, "application/json");
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { reply = $"服務錯誤：{ex.Message}", draft = (object?)null });
        }
    }

    // GET /templates
    [HttpGet("")]
    public async Task<IActionResult> Index(Guid? selected, string? filter, string? search, int page = 1)
    {
        const int pageSize = 10;
        var vm = new TemplatesIndexViewModel
        {
            Filter = filter ?? "all",
            Search = search ?? string.Empty,
            Page = Math.Max(1, page),
            PageSize = pageSize
        };

        try
        {
            var all = await Api.GetFromJsonAsync<List<TemplateSummaryContract>>("/api/templates", JsonOpts) ?? [];

            // 篩選
            IEnumerable<TemplateSummaryContract> filtered = all;
            if (vm.Filter == "active")
                filtered = filtered.Where(t => t.IsActive);
            else if (vm.Filter == "inactive")
                filtered = filtered.Where(t => !t.IsActive);

            if (!string.IsNullOrWhiteSpace(vm.Search))
            {
                var q = vm.Search.Trim();
                filtered = filtered.Where(t =>
                    t.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    t.Code.Contains(q, StringComparison.OrdinalIgnoreCase));
            }

            var list = filtered.ToList();
            vm.TotalCount = list.Count;
            vm.Templates = list.Skip((vm.Page - 1) * pageSize).Take(pageSize).ToList();

            // Selected：優先用 URL 參數，否則取目前頁第一筆
            vm.Selected = selected.HasValue
                ? all.FirstOrDefault(t => t.Id == selected)
                : vm.Templates.FirstOrDefault();
        }
        catch { }
        return View(vm);
    }

    // GET /templates/{id}/edit
    [HttpGet("{id:guid}/edit")]
    public async Task<IActionResult> Edit(Guid id)
    {
        TemplateSummaryContract? template = null;
        try { template = await Api.GetFromJsonAsync<TemplateSummaryContract>($"/api/templates/{id}", JsonOpts); }
        catch { }

        if (template is null) return NotFound();

        var v = template.CurrentVersion;
        var vm = new EditTemplateViewModel
        {
            TemplateId = id,
            CurrentVersionId = v?.Id ?? Guid.Empty,
            FlowDesignerBaseUrl = FlowDesignerBaseUrl,
            FlowDesignerApiBaseUrl = FlowDesignerApiBaseUrl,
            Form = new EditTemplateFormModel
            {
                Name = template.Name,
                Description = template.Description,
                DefaultOutputTarget = template.DefaultOutputTarget,
                Notes = v?.Notes,
                Fields = v?.Fields.OrderBy(f => f.SortOrder).Select(f => new CreateTemplateFieldInput
                {
                    Key = f.Key,
                    Label = f.Label,
                    FieldType = MapFieldTypeToInt(f.FieldType),
                    IsRequired = f.IsRequired,
                    SortOrder = f.SortOrder,
                    OptionsRaw = f.Options.Any() ? string.Join(",", f.Options) : null
                }).ToList() ?? [],
                Topics = v?.Topics.OrderBy(t => t.SortOrder).Select(t => new CreateTemplateTopicInput
                {
                    Id = t.Id,
                    Code = t.Code,
                    Name = t.Name,
                    Description = t.Description,
                    OwnerDepartmentHint = t.OwnerDepartmentHint,
                    CompletionCriteria = t.CompletionCriteria,
                    IsRequired = t.IsRequired,
                    SortOrder = t.SortOrder,
                    WorkflowTemplateId = t.WorkflowTemplateId,
                    AiInstructions = t.AiInstructions,
                    TriggersJson = t.TriggersJson
                }).ToList() ?? []
            },
            WorkflowTemplates = await FetchWorkflowTemplatesAsync()
        };
        return View(vm);
    }

    // POST /templates/{id}/edit
    [HttpPost("{id:guid}/edit")]
    public async Task<IActionResult> Edit(Guid id, EditTemplateFormModel form)
    {
        if (string.IsNullOrWhiteSpace(form.Name))
            ModelState.AddModelError(nameof(form.Name), "名稱為必填");
        if (!ModelState.IsValid)
        {
            // 重建 ViewModel 以取得 CurrentVersionId
            TemplateSummaryContract? t = null;
            try { t = await Api.GetFromJsonAsync<TemplateSummaryContract>($"/api/templates/{id}", JsonOpts); }
            catch { }
            return View(new EditTemplateViewModel
            {
                TemplateId = id,
                CurrentVersionId = t?.CurrentVersion?.Id ?? Guid.Empty,
                FlowDesignerBaseUrl = FlowDesignerBaseUrl,
                FlowDesignerApiBaseUrl = FlowDesignerApiBaseUrl,
                Form = form,
                WorkflowTemplates = await FetchWorkflowTemplatesAsync()
            });
        }

        try
        {
            // 永遠先 PATCH 基本資訊
            var patchResp = await Api.PatchAsJsonAsync($"/api/templates/{id}", new
            {
                name = form.Name,
                description = form.Description ?? string.Empty,
                defaultOutputTarget = form.DefaultOutputTarget ?? string.Empty
            }, JsonOpts);

            if (!patchResp.IsSuccessStatusCode)
            {
                ModelState.AddModelError(string.Empty, $"更新基本資訊失敗：{await patchResp.Content.ReadAsStringAsync()}");
                return View(new EditTemplateViewModel
                {
                    TemplateId = id,
                    CurrentVersionId = Guid.Empty,
                    FlowDesignerBaseUrl = FlowDesignerBaseUrl,
                    FlowDesignerApiBaseUrl = FlowDesignerApiBaseUrl,
                    Form = form,
                    WorkflowTemplates = await FetchWorkflowTemplatesAsync()
                });
            }

            // 取得現行版本以保留 WorkflowJson
            TemplateSummaryContract? current = null;
            try { current = await Api.GetFromJsonAsync<TemplateSummaryContract>($"/api/templates/{id}", JsonOpts); }
            catch { }

            var currentWorkflowJson = current?.CurrentVersion?.WorkflowJson ?? "{\"nodes\":[],\"edges\":[]}";

            // 依 SaveMode 決定如何處理版本
            var versionPayload = new
            {
                notes = form.Notes ?? string.Empty,
                outputDefinitionJson = "{}",
                workflowJson = currentWorkflowJson,
                defaultWorkflowTemplateId = form.DefaultWorkflowTemplateId,
                subjectTemplate = "",
                subjectVariablesJson = "{}",
                fields = form.Fields.Select((f, i) => new
                {
                    key = f.Key,
                    label = f.Label,
                    fieldType = f.FieldType,
                    isRequired = f.IsRequired,
                    sortOrder = f.SortOrder > 0 ? f.SortOrder : i + 1,
                    options = (IReadOnlyCollection<string>?)ParseOptions(f.OptionsRaw)
                }).ToList(),
                topics = form.Topics.Select((t, i) => 
                {
                    var existingTopic = current?.CurrentVersion?.Topics?.FirstOrDefault(et => et.Code == t.Code);
                    return new
                    {
                        code = t.Code,
                        name = t.Name,
                        description = t.Description ?? string.Empty,
                        ownerDepartmentHint = t.OwnerDepartmentHint ?? string.Empty,
                        completionCriteria = t.CompletionCriteria ?? string.Empty,
                        isRequired = t.IsRequired,
                        sortOrder = t.SortOrder > 0 ? t.SortOrder : i + 1,
                        workflowTemplateId = t.WorkflowTemplateId,
                        workflowJson = existingTopic?.WorkflowJson,
                        aiInstructions = t.AiInstructions ?? string.Empty,
                        triggersJson = t.TriggersJson ?? string.Empty
                    };
                }).ToList()
            };

            HttpResponseMessage versionResp;
            if (form.SaveMode == "NewVersion")
            {
                versionResp = await Api.PostAsJsonAsync($"/api/templates/{id}/versions", versionPayload, JsonOpts);
            }
            else
            {
                var currentVersionId = current?.CurrentVersion?.Id;
                if (currentVersionId is null)
                {
                    // 尚無版本時改用新增
                    versionResp = await Api.PostAsJsonAsync($"/api/templates/{id}/versions", versionPayload, JsonOpts);
                }
                else
                {
                    versionResp = await Api.PutAsJsonAsync($"/api/templates/{id}/versions/{currentVersionId}", versionPayload, JsonOpts);
                }
            }

            if (!versionResp.IsSuccessStatusCode)
            {
                ModelState.AddModelError(string.Empty, $"更新版本失敗：{await versionResp.Content.ReadAsStringAsync()}");
                return View(new EditTemplateViewModel
                {
                    TemplateId = id,
                    CurrentVersionId = Guid.Empty,
                    FlowDesignerBaseUrl = FlowDesignerBaseUrl,
                    FlowDesignerApiBaseUrl = FlowDesignerApiBaseUrl,
                    Form = form,
                    WorkflowTemplates = await FetchWorkflowTemplatesAsync()
                });
            }

            return RedirectToAction(nameof(Index), new { selected = id });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"API 錯誤：{ex.Message}");
        }

        return View(new EditTemplateViewModel
        {
            TemplateId = id,
            CurrentVersionId = Guid.Empty,
            FlowDesignerBaseUrl = FlowDesignerBaseUrl,
            FlowDesignerApiBaseUrl = FlowDesignerApiBaseUrl,
            Form = form,
            WorkflowTemplates = await FetchWorkflowTemplatesAsync()
        });
    }

    // POST /templates/{id}/delete
    [HttpPost("{id:guid}/delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var resp = await Api.DeleteAsync($"/api/templates/{id}");
            if (!resp.IsSuccessStatusCode)
                TempData["Error"] = $"停用失敗：{await resp.Content.ReadAsStringAsync()}";
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"API 錯誤：{ex.Message}";
        }
        return RedirectToAction(nameof(Index));
    }

    // GET /templates/create
    [HttpGet("create")]
    public async Task<IActionResult> Create() => View(new CreateTemplateViewModel { WorkflowTemplates = await FetchWorkflowTemplatesAsync() });

    // POST /templates/create
    [HttpPost("create")]
    public async Task<IActionResult> Create(CreateTemplateFormModel form)
    {
        if (string.IsNullOrWhiteSpace(form.Code))
            ModelState.AddModelError(nameof(form.Code), "代碼為必填");
        if (string.IsNullOrWhiteSpace(form.Name))
            ModelState.AddModelError(nameof(form.Name), "名稱為必填");

        if (!ModelState.IsValid)
            return View(new CreateTemplateViewModel { Form = form, WorkflowTemplates = await FetchWorkflowTemplatesAsync() });

        var payload = new
        {
            code = form.Code,
            name = form.Name,
            description = form.Description ?? string.Empty,
            defaultOutputTarget = form.DefaultOutputTarget ?? string.Empty,
            notes = form.Notes ?? string.Empty,
            outputDefinitionJson = "{}",
            workflowJson = "{\"nodes\":[],\"edges\":[]}",
            defaultWorkflowTemplateId = form.DefaultWorkflowTemplateId,
            subjectTemplate = "",
            subjectVariablesJson = "{}",
            fields = form.Fields.Select((f, i) => new
            {
                key = f.Key,
                label = f.Label,
                fieldType = f.FieldType,
                isRequired = f.IsRequired,
                sortOrder = f.SortOrder > 0 ? f.SortOrder : i + 1,
                options = (IReadOnlyCollection<string>?)null
            }).ToList(),
            topics = form.Topics.Select((t, i) => new
            {
                code = t.Code,
                name = t.Name,
                description = t.Description ?? string.Empty,
                ownerDepartmentHint = t.OwnerDepartmentHint ?? string.Empty,
                completionCriteria = t.CompletionCriteria ?? string.Empty,
                isRequired = t.IsRequired,
                sortOrder = t.SortOrder > 0 ? t.SortOrder : i + 1,
                workflowTemplateId = t.WorkflowTemplateId,
                workflowJson = (string?)null,
                aiInstructions = t.AiInstructions ?? string.Empty,
                triggersJson = t.TriggersJson ?? string.Empty
            }).ToList()
        };

        try
        {
            var resp = await Api.PostAsJsonAsync("/api/templates", payload, JsonOpts);
            if (resp.IsSuccessStatusCode)
            {
                var created = await resp.Content.ReadFromJsonAsync<TemplateSummaryContract>(JsonOpts);
                if (created is not null)
                    return RedirectToAction(nameof(Index), new { selected = created.Id });
            }

            var err = await resp.Content.ReadAsStringAsync();
            ModelState.AddModelError(string.Empty, $"建立失敗：{err}");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"API 錯誤：{ex.Message}");
        }

        return View(new CreateTemplateViewModel { Form = form, WorkflowTemplates = await FetchWorkflowTemplatesAsync() });
    }
}
