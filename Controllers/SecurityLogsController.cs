
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data;
using SmartPark.Models;
using System.Text;

namespace SmartPark.Controllers;

[Authorize(Policy = PermissionCatalog.SecurityLogView)]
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        await _context.SecurityLogs.ExecuteDeleteAsync();
        TempData["Success"] = "Security logs cleared.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Download()
    {
        var logs = await _context.SecurityLogs
            .OrderByDescending(log => log.CreatedAt)
            .ToListAsync();
        if (logs.Count == 0)
        {
            TempData["Error"] = "There are no security logs to save.";
            return RedirectToAction(nameof(Index));
        }

        var fileName = $"security-logs-{DateTime.UtcNow:yyyyMMdd-HHmmss}.txt";
        var builder = new StringBuilder();
        builder.AppendLine("SMARTPARK SECURITY LOG EXPORT");
        builder.AppendLine($"Exported: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        builder.AppendLine();
        foreach (var log in logs)
        {
            builder.AppendLine($"{log.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC | {log.UserName ?? "-"} | {log.Action}");
            builder.AppendLine(log.Description ?? "-");
            builder.AppendLine();
        }

        return File(
            Encoding.UTF8.GetBytes(builder.ToString()),
            "text/plain",
            fileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DownloadAndClear()
    {
        var logs = await _context.SecurityLogs
            .OrderByDescending(log => log.CreatedAt)
            .ToListAsync();
        if (logs.Count == 0)
        {
            TempData["Error"] = "There are no security logs to download.";
            return RedirectToAction(nameof(Index));
        }

        var fileName = $"security-logs-{DateTime.UtcNow:yyyyMMdd-HHmmss}.txt";
        var builder = new StringBuilder();
        builder.AppendLine("SMARTPARK SECURITY LOG EXPORT");
        builder.AppendLine($"Exported and cleared: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        builder.AppendLine();
        foreach (var log in logs)
        {
            builder.AppendLine($"{log.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC | {log.UserName ?? "-"} | {log.Action}");
            builder.AppendLine(log.Description ?? "-");
            builder.AppendLine();
        }

        await _context.SecurityLogs.ExecuteDeleteAsync();
        return File(
            Encoding.UTF8.GetBytes(builder.ToString()),
            "text/plain",
            fileName);
    }
}
