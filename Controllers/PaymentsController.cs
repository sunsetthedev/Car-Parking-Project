using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Services.Business;
using SmartPark.ViewModels;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using SmartPark.Models;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.Data;
using System.Text;

namespace SmartPark.Controllers;

public sealed class PaymentsController(
    PaymentService paymentService,
    SmartParkBusinessDbContext businessContext,
    ApplicationDbContext applicationContext,
    ILogger<PaymentsController> logger) : Controller
{
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.CashHandoffView)]
    public async Task<IActionResult> Index(string? tab, CancellationToken cancellationToken)
    {
        ViewBag.ActiveTab = tab?.Trim().ToLowerInvariant() switch
        {
            "payments" => "payments",
            "monthly" => "monthly",
            "daily" => "daily",
            "income" => "income",
            _ => User.IsInRole("Admin") ? "income" : "daily"
        };
        var payments = await paymentService.GetRecentPaymentsAsync(cancellationToken);
        var receivedByIds = payments
            .Select(payment => payment.ReceivedByUserId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();
        var receiverNames = await applicationContext.Users
            .AsNoTracking()
            .Where(user => receivedByIds.Contains(user.Id))
            .Select(user => new { user.Id, user.FullName, user.UserName })
            .ToListAsync(cancellationToken);
        foreach (var payment in payments)
        {
            var receiver = receiverNames.FirstOrDefault(user => user.Id == payment.ReceivedByUserId);
            payment.ReceivedByName = !string.IsNullOrWhiteSpace(receiver?.FullName)
                ? receiver.FullName
                : receiver?.UserName ?? "Unknown cashier";
        }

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

        if (User.HasClaim(PermissionCatalog.Type, PermissionCatalog.CashHandoffView))
        {
                var localNow = DateTime.UtcNow.AddMinutes(330);
                var localToday = localNow.Date;
                var todayStartUtc = localToday.AddMinutes(-330);
                var monthStartUtc = new DateTime(localToday.Year, localToday.Month, 1, 0, 0, 0, DateTimeKind.Utc)
                    .AddMinutes(-330);

                var parkingPayments = await businessContext.ParkingPayments
                    .AsNoTracking()
                    .Where(payment => payment.PaymentStatus == "Paid")
                    .ToListAsync(cancellationToken);
                var membershipPayments = await businessContext.MembershipPayments
                    .AsNoTracking()
                    .Where(payment => payment.PaymentStatus == "Paid")
                    .ToListAsync(cancellationToken);

                var todayParking = parkingPayments
                    .Where(payment => payment.PaymentDate >= todayStartUtc)
                    .Sum(payment => payment.Amount);
                var todayMembership = membershipPayments
                    .Where(payment => payment.PaymentDate >= todayStartUtc)
                    .Sum(payment => payment.Amount);
                var monthParking = parkingPayments
                    .Where(payment => payment.PaymentDate >= monthStartUtc)
                    .Sum(payment => payment.Amount);
                var monthMembership = membershipPayments
                    .Where(payment => payment.PaymentDate >= monthStartUtc)
                    .Sum(payment => payment.Amount);

                var cashierRows = parkingPayments
                    .Select(payment => new
                    {
                        payment.ReceivedByUserId,
                        payment.Amount,
                        payment.PaymentDate
                    })
                    .Concat(membershipPayments.Select(payment => new
                    {
                        payment.ReceivedByUserId,
                        payment.Amount,
                        payment.PaymentDate
                    }))
                    .GroupBy(payment => payment.ReceivedByUserId)
                    .Select(group => new
                    {
                        UserId = group.Key,
                        Today = group
                            .Where(payment => payment.PaymentDate >= todayStartUtc)
                            .Sum(payment => payment.Amount),
                        Month = group
                            .Where(payment => payment.PaymentDate >= monthStartUtc)
                            .Sum(payment => payment.Amount),
                        Count = group.Count()
                    })
                    .ToList();

                var cashierUserIds = cashierRows.Select(row => row.UserId).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
                var cashierUsers = await applicationContext.Users
                    .AsNoTracking()
                    .Where(user => cashierUserIds.Contains(user.Id))
                    .Select(user => new { user.Id, user.FullName, user.UserName })
                    .ToListAsync(cancellationToken);

                ViewBag.IncomeDashboard = new IncomeDashboardViewModel
                {
                    TodayIncome = todayParking + todayMembership,
                    MonthIncome = monthParking + monthMembership,
                    ParkingIncome = parkingPayments.Sum(payment => payment.Amount),
                    MembershipIncome = membershipPayments.Sum(payment => payment.Amount),
                    PaymentCount = parkingPayments.Count + membershipPayments.Count,
                    ConfirmedHandoffs = await businessContext.DailyCashHandoffs
                        .CountAsync(handoff => handoff.Status == "Confirmed", cancellationToken),
                    Cashiers = cashierRows
                        .Select(row =>
                        {
                            var cashier = cashierUsers.FirstOrDefault(user => user.Id == row.UserId);
                            return new CashierIncomeViewModel
                            {
                                Name = !string.IsNullOrWhiteSpace(cashier?.FullName)
                                    ? cashier.FullName
                                    : cashier?.UserName ?? "Unknown cashier",
                                TodayIncome = row.Today,
                                MonthIncome = row.Month,
                                PaymentCount = row.Count
                            };
                        })
                        .OrderByDescending(row => row.MonthIncome)
                        .ToList()
                };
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

    [HttpGet]
    [Authorize(Policy = PermissionCatalog.CashHandoffView)]
    public async Task<IActionResult> ExportDailyCsv(CancellationToken cancellationToken)
    {
        var handoffs = await businessContext.DailyCashHandoffs
            .AsNoTracking()
            .OrderByDescending(handoff => handoff.HandoffDate)
            .Take(500)
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("Date,Parking Income,Membership Income,Total Income,Submitted By,Submitted At,Status");
        foreach (var handoff in handoffs)
        {
            csv.AppendLine(string.Join(",",
                EscapeCsv(handoff.HandoffDate.ToString("yyyy-MM-dd")),
                handoff.ParkingIncome.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                handoff.MembershipIncome.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                handoff.TotalIncome.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                EscapeCsv(handoff.SubmittedByName),
                EscapeCsv(handoff.SubmittedAt.ToString("yyyy-MM-dd HH:mm:ss")),
                EscapeCsv(handoff.Status)));
        }

        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),
            "text/csv", $"daily-cash-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpGet]
    [Authorize(Policy = PermissionCatalog.CashMonthlyView)]
    public async Task<IActionResult> ExportMonthlyCsv(CancellationToken cancellationToken)
    {
        var monthly = await businessContext.DailyCashHandoffs
            .AsNoTracking()
            .Where(handoff => handoff.Status == "Confirmed")
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("Month,Parking Income,Membership Income,Total Income,Confirmed Handoffs");
        foreach (var month in monthly
                     .GroupBy(handoff => new { handoff.HandoffDate.Year, handoff.HandoffDate.Month })
                     .Select(group => new
                     {
                         group.Key.Year,
                         group.Key.Month,
                         Parking = group.Sum(item => item.ParkingIncome),
                         Membership = group.Sum(item => item.MembershipIncome),
                         Total = group.Sum(item => item.TotalIncome),
                         Count = group.Count()
                     })
                     .OrderByDescending(item => item.Year)
                     .ThenByDescending(item => item.Month))
        {
            csv.AppendLine(string.Join(",",
                EscapeCsv(new DateTime(month.Year, month.Month, 1).ToString("yyyy-MM")),
                month.Parking.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                month.Membership.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                month.Total.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                month.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),
            "text/csv", $"monthly-cash-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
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
