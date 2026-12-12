using Microsoft.AspNetCore.Mvc;

namespace SmartPark.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Error() => View();
}
