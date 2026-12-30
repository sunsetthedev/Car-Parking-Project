using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Services.Business;
using SmartPark.ViewModels;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using SmartPark.Models;
using SmartPark.Data.Business;
using SmartPark.Models.Business;

namespace SmartPark.Controllers;

public sealed class PaymentsController(
    PaymentService paymentService,
    SmartParkBusinessDbContext businessContext,
    ILogger<PaymentsController> logger) : Controller
{
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.CashHandoffView)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var payments = await paymentService.GetRecentPaymentsAsync(cancellationToken);
        var pendingMemberships = await paymentService.GetPendingMembershipsAsync(cancellationToken);
        var unpaidParkingSessions = await paymentService.GetUnpaidParkingSessionsAsync(cancellationToken);
        ViewBag.DailyHandoffs = await businessContext.DailyCashHandoffs
            .AsNoTracking()
            .OrderByDescending(handoff => handoff.HandoffDate)
            .Take(30)
            .Select(handoff => new DailyCashHandoffViewModel
            {
                DailyCashHandoffId = handoff.DailyCashHandoffId,
                HandoffDate = handoff.HandoffDate,
                ParkingIncome = handoff.ParkingIncome,
                MembershipIncome = handoff.MembershipIncome,
                TotalIncome = handoff.TotalIncome,
                SubmittedByName = handoff.SubmittedByName,
                SubmittedAt = handoff.SubmittedAt,
                Status = handoff.Status
            })
            .ToListAsync(cancellationToken);
        if (User.HasClaim(PermissionCatalog.Type, PermissionCatalog.CashMonthlyView))
        {
            var confirmedMonthly = await businessContext.DailyCashHandoffs
                .AsNoTracking()
                .Where(handoff => handoff.Status == "Confirmed")
                .OrderByDescending(handoff => handoff.HandoffDate)
                .Select(handoff => new
                {
                    handoff.HandoffDate,
                    handoff.ParkingIncome,
                    handoff.MembershipIncome,
                    handoff.TotalIncome
                })
                .ToListAsync(cancellationToken);

            ViewBag.MonthlyCash = confirmedMonthly
                .GroupBy(handoff => new
                {
                    handoff.HandoffDate.Year,
                    handoff.HandoffDate.Month
                })
                .Select(group => new MonthlyCashViewModel
                {
                    Year = group.Key.Year,
                    Month = group.Key.Month,
                    ParkingIncome = group.Sum(item => item.ParkingIncome),
                    MembershipIncome = group.Sum(item => item.MembershipIncome),
                    TotalIncome = group.Sum(item => item.TotalIncome),
                    ConfirmedHandoffs = group.Count()
                })
                .OrderByDescending(item => item.Year)
                .ThenByDescending(item => item.Month)
                .Take(24)
                .ToList();
        }
        return View(new PaymentListViewModel(payments, pendingMemberships, unpaidParkingSessions));
    }

    [HttpGet]
    [Authorize(Policy = PermissionCatalog.PaymentCreate)]
    public async Task<IActionResult> Create(
        string? paymentType,
        int? parkingSessionId,
        int? parkingMembershipId,
        CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Cashier"))
            return Forbid();

        var viewModel = new PaymentCreateViewModel
        {
            PaymentType = paymentType is "Parking" or "Membership" ? paymentType : string.Empty,
            ParkingSessionId = parkingSessionId,
            ParkingMembershipId = parkingMembershipId
        };
        await PopulateMethodsAsync(viewModel, cancellationToken);
        viewModel.PaymentMethodId = viewModel.PaymentMethods.FirstOrDefault()?.PaymentMethodId ?? 0;
        return View("Form", viewModel);
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.PaymentCreate)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        PaymentCreateViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Cashier"))
            return Forbid();

        if (!ModelState.IsValid)
        {
            await PopulateMethodsAsync(viewModel, cancellationToken);
            return View("Form", viewModel);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        try
        {
            var result = await paymentService.CreateAsync(viewModel, userId, cancellationToken);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Message!);
                await PopulateMethodsAsync(viewModel, cancellationToken);
                return View("Form", viewModel);
            }

            if (viewModel.PaymentType == "Parking" &&
                viewModel.ParkingSessionId is > 0)
            {
                var ticketNumber = await paymentService.GetParkingTicketNumberAsync(
                    viewModel.ParkingSessionId.Value,
                    cancellationToken);
                if (ticketNumber is not null)
                {
                    TempData["Success"] = $"Cash payment recorded. Receipt: {result.ReceiptId}";
                    return RedirectToAction("Exit", "ParkingSessions", new { search = ticketNumber });
                }
            }

            TempData["SuccessMessage"] = $"Payment recorded. Receipt: {result.ReceiptId}";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "Could not save a payment record.");
            ModelState.AddModelError(
                string.Empty,
                "The payment could not be saved. Check that the selected record, payment method, and cashier account are still valid.");
            await PopulateMethodsAsync(viewModel, cancellationToken);
            return View("Form", viewModel);
        }
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.CashHandoffSubmit)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitDailyHandoff(DateTime date, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Staff"))
            return Forbid();

        var handoffDate = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        var localToday = DateTime.UtcNow.AddMinutes(330).Date;
        if (date.Date > localToday)
        {
            TempData["Error"] = "A future work date cannot be submitted.";
            return RedirectToAction(nameof(Index));
        }

        var storedHandoffDate = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        var existing = await businessContext.DailyCashHandoffs
            .AnyAsync(handoff => handoff.HandoffDate == storedHandoffDate, cancellationToken);
        if (existing)
        {
            TempData["Error"] = "A handoff has already been submitted for this date.";
            return RedirectToAction(nameof(Index));
        }

        var utcStart = DateTime.SpecifyKind(date.Date.AddMinutes(-390), DateTimeKind.Utc);
        var utcEnd = utcStart.AddDays(1);
        var parkingIncome = await businessContext.ParkingPayments
            .Where(payment => payment.PaymentDate >= utcStart &&
                              payment.PaymentDate < utcEnd &&
                              payment.PaymentStatus == "Paid")
            .SumAsync(payment => (decimal?)payment.Amount, cancellationToken) ?? 0m;
        var membershipIncome = await businessContext.MembershipPayments
            .Where(payment => payment.PaymentDate >= utcStart &&
                              payment.PaymentDate < utcEnd &&
                              payment.PaymentStatus == "Paid")
            .SumAsync(payment => (decimal?)payment.Amount, cancellationToken) ?? 0m;

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        businessContext.DailyCashHandoffs.Add(new DailyCashHandoff
        {
            HandoffDate = storedHandoffDate,
            ParkingIncome = parkingIncome,
            MembershipIncome = membershipIncome,
            TotalIncome = parkingIncome + membershipIncome,
            SubmittedByUserId = userId,
            SubmittedByName = User.Identity?.Name ?? "Staff",
            SubmittedAt = DateTime.UtcNow,
            Status = "Pending"
        });
        await businessContext.SaveChangesAsync(cancellationToken);

        TempData["SuccessMessage"] =
            $"Daily parking and membership income for {handoffDate:dd MMM yyyy} was sent to the cashier.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.CashHandoffConfirm)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmDailyHandoff(int id, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Cashier"))
            return Forbid();

        var handoff = await businessContext.DailyCashHandoffs
            .FirstOrDefaultAsync(item => item.DailyCashHandoffId == id, cancellationToken);
        if (handoff is null)
            return NotFound();
        if (handoff.Status == "Confirmed")
        {
            TempData["Error"] = "This daily handoff is already confirmed.";
            return RedirectToAction(nameof(Index));
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (string.Equals(handoff.SubmittedByUserId, userId, StringComparison.Ordinal))
        {
            TempData["Error"] = "The submitting staff account cannot confirm this handoff.";
            return RedirectToAction(nameof(Index));
        }

        handoff.Status = "Confirmed";
        handoff.ConfirmedByUserId = userId;
        handoff.ConfirmedByName = User.Identity?.Name ?? "Cashier";
        handoff.ConfirmedAt = DateTime.UtcNow;
        await businessContext.SaveChangesAsync(cancellationToken);

        TempData["SuccessMessage"] =
            $"Daily handoff for {handoff.HandoffDate:dd MMM yyyy} was confirmed.";
        return RedirectToAction(nameof(Index));
    }

    private bool IsCashier() =>
        User.Identity?.IsAuthenticated == true
        && (User.IsInRole("Cashier") || User.IsInRole("Admin"))
        && !string.IsNullOrWhiteSpace(User.FindFirstValue(ClaimTypes.NameIdentifier));

    private async Task PopulateMethodsAsync(
        PaymentCreateViewModel viewModel,
        CancellationToken cancellationToken)
    {
        viewModel.PaymentMethods = await paymentService.GetActiveMethodsAsync(cancellationToken);
        viewModel.ParkingSessions = await paymentService.GetUnpaidParkingSessionsAsync(cancellationToken);
        viewModel.Memberships = await paymentService.GetPendingMembershipsAsync(cancellationToken);
    }
}
