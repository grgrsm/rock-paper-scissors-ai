using Microsoft.AspNetCore.Mvc;

namespace MoveGame.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Error()
    {
        return Content("Something went wrong. Please reload the page.");
    }
}
