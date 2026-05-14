using System.Net.Http.Json;
using ConsensusFlow.Portal.Models.ViewModels;
using CoreUtil;
using Microsoft.AspNetCore.Mvc;

namespace ConsensusFlow.Portal.Controllers;

[Auth2(checkPrivilege: false)]
public class HomeController(IHttpClientFactory httpClientFactory) : Controller
{
    private HttpClient Api => httpClientFactory.CreateClient("ApiClient");

    public async Task<IActionResult> Index()
    {
        var vm = new DashboardViewModel();
        try
        {
            vm.Health = await Api.GetFromJsonAsync<HealthResponse>("/api/health");
            var allCases = await Api.GetFromJsonAsync<List<CaseSummaryContract>>("/api/cases") ?? [];
            vm.RecentCases = allCases.Where(c => c.Status != "Voided").ToList();
        }
        catch
        {
            // API 不可達時顯示空狀態
        }
        return View(vm);
    }

    public IActionResult Docs()
    {
        ViewData["NavActive"] = "Docs";
        return View();
    }
}
