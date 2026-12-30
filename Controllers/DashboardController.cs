
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data;
using SmartPark.Data.Business;
using SmartPark.ViewModels;
using SmartPark.Models;

namespace SmartPark.Controllers;

[Authorize(Policy = PermissionCatalog.DashboardView)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _identityContext;
    private readonly SmartParkBusinessDbContext _businessContext;

    public DashboardController(
        ApplicationDbContext identityContext,
        SmartParkBusinessDbContext businessContext)
    {
        _identityContext = identityContext;
        _businessContext = businessContext;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var role = User.IsInRole("Admin")
            ? "Admin"
            : User.IsInRole("Cashier")
                ? "Cashier"
                : "Staff";

        var today = DateTime.UtcNow.Date;
        var model = new SmartPark.ViewModels.DashboardViewModel
        {
            Role = role,
            UserName = User.Identity?.Name ?? "User",
            ActiveSessions = await _businessContext.ParkingSessions
                .CountAsync(session => session.SessionStatus == "Active", cancellationToken),
            AvailableSpots = await _businessContext.ParkingSpots
                .CountAsync(spot => spot.IsAvailableForUse &&
                    spot.DeletedAt == null &&
                    spot.SpotStatus == "Available", cancellationToken),
            PendingMemberships = await _businessContext.Memberships
                .CountAsync(membership => membership.MembershipStatus == "Pending", cancellationToken),
            UnpaidParkingSessions = await _businessContext.ParkingSessions
                .CountAsync(session => session.ParkingFee > 0 &&
                    !_businessContext.ParkingPayments.Any(payment =>
                        payment.ParkingSessionId == session.ParkingSessionId), cancellationToken),
            EntriesToday = await _businessContext.ParkingSessions
                .CountAsync(session => session.EntryTime >= today, cancellationToken),
            ExitsToday = await _businessContext.ParkingSessions
                .CountAsync(session => session.ExitTime >= today, cancellationToken),
            PaymentsToday = await _businessContext.ParkingPayments
                .Where(payment => payment.PaymentDate >= today)
                .SumAsync(payment => (decimal?)payment.Amount, cancellationToken) ?? 0m
        };

        if (role == "Admin")
        {
            model.TotalUsers = await _identityContext.Users
                .CountAsync(user => user.DeletedAt == null, cancellationToken);
            model.ActiveUsers = await _identityContext.Users
                .CountAsync(user => user.IsActive && user.DeletedAt == null, cancellationToken);
            model.TotalNotifications = await _identityContext.Notifications
                .CountAsync(notification => notification.DeletedAt == null, cancellationToken);
            model.TotalSecurityLogs = await _identityContext.SecurityLogs
                .CountAsync(cancellationToken);
        }

        model.PaymentsToday += await _businessContext.MembershipPayments
            .Where(payment => payment.PaymentDate >= today)
            .SumAsync(payment => (decimal?)payment.Amount, cancellationToken) ?? 0m;

        ViewData["Title"] = role == "Admin"
            ? "Administration dashboard"
            : role == "Cashier"
                ? "Cashier dashboard"
                : "Entry operations dashboard";

        return View(model);
    }
}
