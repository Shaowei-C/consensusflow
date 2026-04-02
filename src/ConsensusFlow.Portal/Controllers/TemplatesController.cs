using System.Net.Http.Json;
using System.Text.Json;
using ConsensusFlow.Portal.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace ConsensusFlow.Portal.Controllers;

[Route("templates")]
public class TemplatesController(IHttpClientFactory httpClientFactory) : Controller
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private HttpClient Api => httpClientFactory.CreateClient("ApiClient");

    // GET /templates
    [HttpGet("")]
    public async Task<IActionResult> Index(Guid? selected)
    {
        var vm = new TemplatesIndexViewModel();
        try
        {
            vm.Templates = await Api.GetFromJsonAsync<List<TemplateSummaryContract>>("/api/templates", JsonOpts) ?? [];
            vm.Selected = selected.HasValue
                ? vm.Templates.FirstOrDefault(t => t.Id == selected)
                : vm.Templates.FirstOrDefault();
        }
        catch { }
        return View(vm);
    }

    // GET /templates/create
    [HttpGet("create")]
    public IActionResult Create() => View(new CreateTemplateViewModel());

    // POST /templates/create
    [HttpPost("create")]
    public async Task<IActionResult> Create(CreateTemplateFormModel form)
    {
        if (string.IsNullOrWhiteSpace(form.Code))
            ModelState.AddModelError(nameof(form.Code), "代碼為必填");
        if (string.IsNullOrWhiteSpace(form.Name))
            ModelState.AddModelError(nameof(form.Name), "名稱為必填");

        if (!ModelState.IsValid)
            return View(new CreateTemplateViewModel { Form = form });

        var payload = new
        {
            code = form.Code,
            name = form.Name,
            description = form.Description ?? string.Empty,
            defaultOutputTarget = form.DefaultOutputTarget ?? string.Empty,
            notes = form.Notes ?? string.Empty,
            outputDefinitionJson = "{}",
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
                isRequired = t.IsRequired,
                sortOrder = t.SortOrder > 0 ? t.SortOrder : i + 1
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

        return View(new CreateTemplateViewModel { Form = form });
    }
}
