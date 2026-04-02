using System.Net.Http.Json;
using System.Text.Json;
using ConsensusFlow.Portal.Models.ViewModels;
using CoreUtil;
using Microsoft.AspNetCore.Mvc;

namespace ConsensusFlow.Portal.Controllers;

[Auth2(checkPrivilege: false)]
[Route("cases")]
public class CasesController(IHttpClientFactory httpClientFactory) : Controller
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private HttpClient Api => httpClientFactory.CreateClient("ApiClient");

    // GET /cases
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var vm = new CasesIndexViewModel();
        try
        {
            var all = await Api.GetFromJsonAsync<List<CaseSummaryContract>>("/api/cases", JsonOpts) ?? [];
            vm.Cases = all.Where(c => c.Status != "Voided").ToList();
        }
        catch { }
        return View(vm);
    }

    // GET /cases/create
    [HttpGet("create")]
    public async Task<IActionResult> Create()
    {
        var vm = new CreateCaseViewModel();
        try
        {
            vm.Templates = await Api.GetFromJsonAsync<List<TemplateSummaryContract>>("/api/templates", JsonOpts) ?? [];
        }
        catch { }
        // 從 SSO 取得發起人資訊（Dev 環境 SSOEnabled=N 時為空字串）
        if (!string.IsNullOrWhiteSpace(Basis.EmployeeId))
        {
            vm.Form.InitiatorId = Basis.EmployeeId;
            vm.Form.InitiatorName = Basis.UserDesc ?? Basis.EmployeeId;
        }
        return View(vm);
    }

    // POST /cases/create
    [HttpPost("create")]
    public async Task<IActionResult> Create(CreateCaseFormModel form)
    {
        // 固定對應到 API 頂層欄位的 key
        var knownKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "part-number", "requesting-department", "background", "project-code", "due-date", "priority" };

        var fv = form.FieldValues ?? new Dictionary<string, string>();

        var payload = new
        {
            templateVersionId = form.TemplateVersionId,
            partNumber = fv.GetValueOrDefault("part-number", ""),
            requestingDepartment = fv.GetValueOrDefault("requesting-department", ""),
            background = fv.GetValueOrDefault("background", ""),
            dueDate = form.DueDate,
            initiatorName = form.InitiatorName,
            projectCode = fv.TryGetValue("project-code", out var pc) ? pc : null,
            priority = form.Priority,
            additionalFieldValues = fv
                .Where(kv => !knownKeys.Contains(kv.Key))
                .ToDictionary(kv => kv.Key, kv => kv.Value),
            participants = (form.Participants ?? [])
                .Where(p => !string.IsNullOrWhiteSpace(p.Name))
                .Select(p => new
                {
                    employeeId = p.EmployeeId.Trim(),
                    name = p.Name.Trim(),
                    department = p.Department.Trim(),
                    roleTitle = p.RoleTitle.Trim(),
                    responsibility = p.Responsibility.Trim(),
                    participantRole = p.ParticipantRole,
                    joinStatus = "Invited"
                }).ToList(),
            topicOwners = (form.TopicOwners ?? [])
                .Where(o => !string.IsNullOrWhiteSpace(o.TopicCode) && !string.IsNullOrWhiteSpace(o.EmployeeId))
                .GroupBy(o => o.TopicCode)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(o => new { employeeId = o.EmployeeId, name = o.Name, department = o.Department }).ToList()
                )
        };

        try
        {
            var resp = await Api.PostAsJsonAsync("/api/cases", payload, JsonOpts);
            if (resp.IsSuccessStatusCode)
            {
                var created = await resp.Content.ReadFromJsonAsync<CaseDetailContract>(JsonOpts);
                if (created is not null)
                    return RedirectToAction(nameof(Detail), new { id = created.Id });
            }

            var err = await resp.Content.ReadAsStringAsync();
            ModelState.AddModelError(string.Empty, $"建立失敗：{err}");
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, $"API 錯誤：{ex.Message}");
        }

        var vm = new CreateCaseViewModel { Form = form };
        try { vm.Templates = await Api.GetFromJsonAsync<List<TemplateSummaryContract>>("/api/templates", JsonOpts) ?? []; }
        catch { }
        return View(vm);
    }

    // GET /cases/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Detail(Guid id)
    {
        var vm = new CaseDetailViewModel();
        try
        {
            vm.Case = await Api.GetFromJsonAsync<CaseDetailContract>($"/api/cases/{id}", JsonOpts);
            vm.RecentMessages = await Api.GetFromJsonAsync<List<GroupMessageContract>>($"/api/cases/{id}/messages", JsonOpts) ?? [];
            vm.LatestAiEvaluation = await GetOrNull<AiEvaluationContract>($"/api/cases/{id}/ai/latest");
        }
        catch { }
        return View(vm);
    }

    // GET /cases/{id}/topics
    [HttpGet("{id:guid}/topics")]
    public async Task<IActionResult> Topics(Guid id)
    {
        var vm = new CaseTopicsViewModel();
        try { vm.Case = await Api.GetFromJsonAsync<CaseDetailContract>($"/api/cases/{id}", JsonOpts); }
        catch { }
        return View(vm);
    }

    // GET /cases/{id}/timeline
    [HttpGet("{id:guid}/timeline")]
    public async Task<IActionResult> Timeline(Guid id)
    {
        var vm = new CaseTimelineViewModel();
        try
        {
            vm.Case = await Api.GetFromJsonAsync<CaseDetailContract>($"/api/cases/{id}", JsonOpts);
            vm.Messages = await Api.GetFromJsonAsync<List<GroupMessageContract>>($"/api/cases/{id}/messages", JsonOpts) ?? [];
        }
        catch { }
        return View(vm);
    }

    // GET /cases/{id}/ai-check
    [HttpGet("{id:guid}/ai-check")]
    public async Task<IActionResult> AiCheck(Guid id)
    {
        var vm = new CaseAiCheckViewModel();
        try
        {
            vm.Case = await Api.GetFromJsonAsync<CaseDetailContract>($"/api/cases/{id}", JsonOpts);
            vm.LatestEvaluation = await GetOrNull<AiEvaluationContract>($"/api/cases/{id}/ai/latest");
        }
        catch { }
        return View(vm);
    }

    // POST /cases/{id}/ai-check
    [HttpPost("{id:guid}/ai-check")]
    public async Task<IActionResult> AiCheckRun(Guid id, string requestedBy = "Portal")
    {
        try
        {
            await Api.PostAsJsonAsync($"/api/cases/{id}/ai/check", new { requestedBy }, JsonOpts);
        }
        catch { }
        return RedirectToAction(nameof(AiCheck), new { id });
    }

    // GET /cases/{id}/final-output
    [HttpGet("{id:guid}/final-output")]
    public async Task<IActionResult> FinalOutput(Guid id)
    {
        var vm = new CaseFinalOutputViewModel();
        try
        {
            vm.Case = await Api.GetFromJsonAsync<CaseDetailContract>($"/api/cases/{id}", JsonOpts);
            vm.Draft = await GetOrNull<FinalOutputDraftContract>($"/api/cases/{id}/finalize");
        }
        catch { }
        return View(vm);
    }

    // POST /cases/{id}/void
    [HttpPost("{id:guid}/void")]
    public async Task<IActionResult> Void(Guid id, string reason = "")
    {
        try
        {
            await Api.PostAsJsonAsync($"/api/cases/{id}/void",
                new { requestedBy = "Portal", reason = string.IsNullOrWhiteSpace(reason) ? "使用者作廢" : reason },
                JsonOpts);
        }
        catch { }
        return RedirectToAction(nameof(Detail), new { id });
    }

    // POST /cases/{id}/final-output（結案）
    [HttpPost("{id:guid}/final-output")]
    public async Task<IActionResult> FinalOutputClose(Guid id, string requestedBy = "Portal")
    {
        try
        {
            await Api.PostAsJsonAsync($"/api/cases/{id}/close", new { requestedBy }, JsonOpts);
        }
        catch { }
        return RedirectToAction(nameof(Detail), new { id });
    }

    // GET /cases/employees/search?q= — proxy 到 Auth2Svc 員工查詢
    [HttpGet("employees/search")]
    public async Task<IActionResult> EmployeeSearch([FromQuery] string q, [FromServices] IConfiguration config)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Length < 1)
            return Json(Array.Empty<object>());

        var auth2Url = (config["AppSettings:Auth2Url"] ?? "http://fp-web.fitipower.inc/Auth2Svc/").TrimEnd('/');
        var url = $"{auth2Url}/api/profile/employee/{Uri.EscapeDataString(q)}/active";
        try
        {
            var http = httpClientFactory.CreateClient();
            var resp = await http.GetAsync(url);
            if (!resp.IsSuccessStatusCode)
                return Json(Array.Empty<object>());

            var json = await resp.Content.ReadAsStringAsync();
            return Content(json, "application/json");
        }
        catch
        {
            return Json(Array.Empty<object>());
        }
    }

    private async Task<T?> GetOrNull<T>(string url) where T : class
    {
        try
        {
            var resp = await Api.GetAsync(url);
            if (resp.IsSuccessStatusCode)
                return await resp.Content.ReadFromJsonAsync<T>(JsonOpts);
        }
        catch { }
        return null;
    }
}
