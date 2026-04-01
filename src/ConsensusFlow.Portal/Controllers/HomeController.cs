using System.Net.Http.Json;
using ConsensusFlow.Portal.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace ConsensusFlow.Portal.Controllers;

public class HomeController(IHttpClientFactory httpClientFactory) : Controller
{
    private HttpClient Api => httpClientFactory.CreateClient("ApiClient");

    public async Task<IActionResult> Index()
    {
        var vm = new DashboardViewModel();
        try
        {
            vm.Health = await Api.GetFromJsonAsync<HealthResponse>("/api/health");
            vm.RecentCases = await Api.GetFromJsonAsync<List<CaseSummaryContract>>("/api/cases") ?? [];
        }
        catch
        {
            // API 不可達時顯示空狀態
        }
        return View(vm);
    }
}
