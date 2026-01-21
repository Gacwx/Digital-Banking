using Microsoft.AspNetCore.Mvc;

namespace DigitalBanking.Web.Controllers;

public class ErrorController : Controller
{
    [Route("/Error")]
    public IActionResult Index()
    {
        return View();
    }
}
