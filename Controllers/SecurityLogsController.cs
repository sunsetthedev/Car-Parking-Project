
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data;

namespace SmartPark.Controllers;

[Authorize(Roles = "Admin")]
public class SecurityLogsController : Controller
{
    private readonly ApplicationDbContext _context;

    public SecurityLogsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var logs = await _context.SecurityLogs
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(logs);
    }
}
