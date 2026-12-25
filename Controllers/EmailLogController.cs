
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data;

namespace SmartPark.Controllers;

[Authorize(Roles = "Admin")]
public class EmailLogsController : Controller
{
    private readonly ApplicationDbContext _context;

    public EmailLogsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var emailLogs = await _context.EmailLogs
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(emailLogs);
    }
}
