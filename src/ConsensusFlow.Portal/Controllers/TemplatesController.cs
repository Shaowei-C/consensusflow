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
}
