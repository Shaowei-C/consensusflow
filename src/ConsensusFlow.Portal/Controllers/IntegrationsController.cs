using System.Net.Http.Json;
using System.Text.Json;
using ConsensusFlow.Portal.Models.ViewModels;
using CoreUtil;
using Microsoft.AspNetCore.Mvc;

namespace ConsensusFlow.Portal.Controllers;

[Auth2(checkPrivilege: false)]
[Route("integrations")]
public class IntegrationsController(IHttpClientFactory httpClientFactory) : Controller
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
    private HttpClient Api => httpClientFactory.CreateClient("ApiClient");

    // GET /integrations
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var vm = new IntegrationsIndexViewModel();
        try
        {
            vm.Status = await Api.GetFromJsonAsync<IntegrationsStatusResponse>("/api/integrations/status", JsonOpts);
        }
        catch { }
        return View(vm);
    }
}
