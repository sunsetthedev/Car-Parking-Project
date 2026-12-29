
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data;
using SmartPark.Models;
using SmartPark.Services;
using SmartPark.ViewModels;
using System.Security.Claims;

namespace SmartPark.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<User> _userManager;
    private readonly SecurityLogService _securityLogService;

    public NotificationsController(
        ApplicationDbContext context,
        UserManager<User> userManager,
        SecurityLogService securityLogService)
    {
        _context = context;
        _userManager = userManager;
        _securityLogService = securityLogService;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        var notifications = await _context.Notifications
            .Where(x =>
                x.UserId == userId &&
                x.DeletedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        return View(notifications);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        var notification = await _context.Notifications
            .FirstOrDefaultAsync(x =>
                x.NotificationId == id &&
                x.UserId == userId &&
                x.DeletedAt == null);

        if (notification == null)
        {
            return NotFound();
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            notification.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = PermissionCatalog.NotificationManage)]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadStaffList();

        return View();
    }

    [Authorize(Policy = PermissionCatalog.NotificationManage)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        Notification notification)
    {
        if (!ModelState.IsValid)
        {
            await LoadStaffList();
            return View(notification);
        }

        var staffUsers = await _userManager
            .GetUsersInRoleAsync("Staff");

        var selectedStaff = staffUsers.FirstOrDefault(x =>
            x.Id == notification.UserId &&
            x.IsActive &&
            x.DeletedAt == null);

        if (selectedStaff == null)
        {
            ModelState.AddModelError(
                "UserId",
                "Please select a valid active Staff member.");

            await LoadStaffList();
            return View(notification);
        }

        notification.UserId = selectedStaff.Id;
        notification.CreatedAt = DateTime.UtcNow;
        notification.IsRead = false;
        notification.ReadAt = null;
        notification.UpdatedAt = null;
        notification.DeletedAt = null;

        _context.Notifications.Add(notification);

        await _context.SaveChangesAsync();

        var admin = await _userManager.GetUserAsync(User);

        await _securityLogService.LogAsync(
            action: "Notification Created",
            description:
                $"Notification '{notification.Title}' sent to Staff: {selectedStaff.FullName}",
            userId: admin?.Id,
            userName: admin?.UserName
        );

        TempData["Success"] =
            "Notification created successfully.";

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadStaffList()
    {
        var staffUsers = await _userManager
            .GetUsersInRoleAsync("Staff");

        var activeStaff = staffUsers
            .Where(x =>
                x.IsActive &&
                x.DeletedAt == null)
            .OrderBy(x => x.FullName)
            .ToList();

        ViewBag.StaffUsers = new SelectList(
            activeStaff.Select(x => new
            {
                x.Id,
                DisplayName =
                    x.FullName + " (" + x.Email + ")"
            }),
            "Id",
            "DisplayName"
        );
    }

    [Authorize(Policy = PermissionCatalog.NotificationManage)]
    [HttpGet]
    public async Task<IActionResult> History()
    {
        var notifications = await _context.Notifications
            .Where(x => x.DeletedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        var history = new List<NotificationHistoryViewModel>();

        foreach (var notification in notifications)
        {
            var staff = await _userManager.FindByIdAsync(
                notification.UserId!);

            history.Add(new NotificationHistoryViewModel
            {
                NotificationId = notification.NotificationId,
                StaffName = staff?.FullName ?? "Unknown User",
                StaffEmail = staff?.Email ?? "Unknown",
                Title = notification.Title,
                Message = notification.Message,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt
            });
        }

        return View(history);
    }
}
