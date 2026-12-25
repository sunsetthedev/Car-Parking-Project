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
        return View(new PaymentListViewModel(payments));
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!IsCashier())
            return User.Identity?.IsAuthenticated == true ? Forbid() : Challenge();

        var viewModel = new PaymentCreateViewModel();
        await PopulateMethodsAsync(viewModel, cancellationToken);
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
        && User.IsInRole("Cashier")
        && !string.IsNullOrWhiteSpace(User.FindFirstValue(ClaimTypes.NameIdentifier));

    private async Task PopulateMethodsAsync(
        PaymentCreateViewModel viewModel,
        CancellationToken cancellationToken)
    {
        viewModel.PaymentMethods = await paymentService.GetActiveMethodsAsync(cancellationToken);
    }
}
