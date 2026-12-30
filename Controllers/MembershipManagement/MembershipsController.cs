// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using SmartPark.Services.Business;
using SmartPark.ViewModels;
using SmartPark.Models;

namespace SmartPark.Controllers;

[Authorize(Policy = PermissionCatalog.MembershipView)]
public class MembershipsController : Controller
{
    private readonly IMembershipService _service;

    public MembershipsController(IMembershipService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var memberships =
            await _service.GetAllMembershipsAsync();

        await LoadPurchaseDataAsync();

        ViewBag.PurchaseModel =
            new MembershipPurchaseViewModel
            {
                ActivateImmediately = true
            };

        return View(memberships);
    }

    [HttpGet]
    [Authorize(Policy = PermissionCatalog.MembershipManage)]
    public async Task<IActionResult> Purchase()
    {
        await LoadPurchaseDataAsync();

        return View("Form",
            new MembershipPurchaseViewModel
            {
                ActivateImmediately = true
            });
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.MembershipManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Purchase(
        MembershipPurchaseViewModel model)
    {
        string? userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        if (ModelState.IsValid)
        {
            var error = await _service.CreateMembershipAsync(
                model, userId);

            if (error == null)
            {
                TempData["Success"] =
                    model.ActivateImmediately
                        ? "Membership activated. Cash payment recorded."
                        : "Membership created. Payment is pending.";

                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error);
        }

        await LoadPurchaseDataAsync();

        ViewBag.PurchaseModel = model;
        ViewBag.OpenPurchaseModal = true;

        return View("Index",
            await _service.GetAllMembershipsAsync());
    }

    [HttpGet]
    [Authorize(Policy = PermissionCatalog.MembershipManage)]
    public async Task<IActionResult> CustomerVehicles(int customerId)
    {
        var vehicles = await _service.GetPurchaseVehiclesAsync(customerId);
        return Json(vehicles.Select(vehicle => new
        {
            id = vehicle.Value,
            text = vehicle.Text
        }));
    }

    private async Task LoadPurchaseDataAsync()
    {
        ViewBag.Vehicles =
            await _service.GetPurchaseVehiclesAsync();

        ViewBag.Customers =
            await _service.GetPurchaseCustomersAsync();

        ViewBag.MembershipPlans =
            await _service.GetPurchasePlansAsync();

        ViewBag.OwnedSpots =
            await _service.GetAvailableOwnedSpotsAsync();

        ViewBag.PaymentMethods =
            await _service.GetCustomerPaymentMethodsAsync();

        var plans = await _service.GetAllPlansAsync();

        ViewBag.PlanInformation = plans
            .Where(planItem =>
                planItem.IsActive &&
                planItem.MembershipFee > 0 &&
                planItem.MembershipType >= 1 &&
                planItem.MembershipType <= 3)
            .ToList();
    }

    [HttpGet]
    public async Task<IActionResult> ReservedSpots()
    {
        var spots =
            await _service.GetReservedSpotsAsync();

        // Note by Thiha: Count distinct physical parking spots, not assignment rows.
        ViewBag.TotalSpots = spots.Select(spotItem => spotItem.ParkingSpotId).Distinct().Count();

        ViewBag.AssignedSpots =
            spots.Where(spotItem => spotItem.IsAssigned).Select(spotItem => spotItem.ParkingSpotId).Distinct().Count();

        ViewBag.UnassignedSpots =
            (int)ViewBag.TotalSpots - (int)ViewBag.AssignedSpots;

        return View(spots);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var membership =
            await _service.GetMembershipByIdAsync(id);

        if (membership == null)
        {
            return NotFound();
        }

        if (membership.MembershipStatus == "Expired" &&
            membership.ExpiryDate <= DateTime.UtcNow)
        {
            ViewBag.RenewalPlan =
                await _service.GetPlanByIdAsync(
                    membership.MembershipPlanId);
        }

        return View(membership);
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.MembershipManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Renew(int id)
    {
        string? userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var error =
            await _service.RenewMembershipAsync(id, userId);

        if (error != null)
        {
            TempData["Error"] = error;

            return RedirectToAction(
                nameof(Details), new { id });
        }

        TempData["Success"] =
            "Membership renewed. Payment is pending.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.MembershipManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(
        int id, string reason)
    {
        string? userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var error =
            await _service.CancelMembershipAsync(
                id, reason, userId);

        if (error != null)
        {
            TempData["Error"] = error;

            return RedirectToAction(
                nameof(Details), new { id });
        }

        TempData["Success"] =
            "Membership cancelled successfully.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> History(int vehicleId)
    {
        if (vehicleId <= 0)
        {
            return BadRequest();
        }

        var memberships =
            await _service.GetMembershipHistoryAsync(vehicleId);

        return View(memberships);
    }

    [HttpGet]
    public async Task<IActionResult> Expiring()
    {
        var memberships =
            await _service.GetExpiringMembershipsAsync();

        ViewBag.TotalExpiring = memberships.Count;

        return View(memberships);
    }
}