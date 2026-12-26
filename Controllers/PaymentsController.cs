using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Services.Business;
using SmartPark.ViewModels;
using System.Security.Claims;

namespace SmartPark.Controllers;

public sealed class PaymentsController(
    PaymentService paymentService,
    ILogger<PaymentsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        if (!IsCashier())
            return User.Identity?.IsAuthenticated == true ? Forbid() : Challenge();

        var payments = await paymentService.GetRecentPaymentsAsync(cancellationToken);
        var pendingMemberships = await paymentService.GetPendingMembershipsAsync(cancellationToken);
        var unpaidParkingSessions = await paymentService.GetUnpaidParkingSessionsAsync(cancellationToken);
        return View(new PaymentListViewModel(payments, pendingMemberships, unpaidParkingSessions));
    }

    [HttpGet]
    public async Task<IActionResult> Create(
        string? paymentType,
        int? parkingSessionId,
        int? parkingMembershipId,
        CancellationToken cancellationToken)
    {
        if (!IsCashier())
            return User.Identity?.IsAuthenticated == true ? Forbid() : Challenge();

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
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        PaymentCreateViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!IsCashier())
            return User.Identity?.IsAuthenticated == true ? Forbid() : Challenge();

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
