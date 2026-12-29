
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data;
using SmartPark.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace SmartPark.Controllers;

[Authorize]
    public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;

    public HomeController(ApplicationDbContext context)
    {
        _context = context;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated != true)
            return View("Public");

        if (User.IsInRole("Customer"))
        {
            return RedirectToAction("Index", "CustomerPortal");
        }

        return RedirectToAction("Index", "Dashboard");
    }

    public IActionResult Error()
    {
        return View();
    }
}
