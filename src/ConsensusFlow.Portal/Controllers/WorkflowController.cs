using Microsoft.AspNetCore.Mvc;

namespace ConsensusFlow.Portal.Controllers
{
    public class WorkflowController : Controller
    {
        public IActionResult Index()
        {
            ViewData["NavActive"] = "Workflow";
            return View();
        }
    }
}
