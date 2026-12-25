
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

    public async Task<IActionResult> Index()
    {
        var dashboard = new DashboardViewModel
        {
            TotalUsers = await _context.Users.CountAsync(),

            ActiveUsers = await _context.Users
                .CountAsync(u => u.IsActive),

            TotalNotifications = await _context.Notifications
                .CountAsync(),

            TotalSecurityLogs = await _context.SecurityLogs
                .CountAsync()
        };

        return View(dashboard);
    }

    public IActionResult Error()
    {
        return View();
    }
}
