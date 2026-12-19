using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using SmartPark.Services.Business;
using SmartPark.ViewModels;

namespace SmartPark.Controllers;

[Authorize(Roles = "Admin")]
public class MembershipsController : Controller
{
    private readonly IMembershipService _service;

    public MembershipsController(IMembershipService service)
    {
        _service = service;
    }

    // 1. Membership Index
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var memberships =
            await _service.GetAllMembershipsAsync();

        return View(memberships);
    }

    // 2. Purchase Membership - GET
    [HttpGet]
    public async Task<IActionResult> Purchase()
    {
        ViewBag.Vehicles =
            await _service.GetPurchaseVehiclesAsync();

        ViewBag.MembershipPlans =
            await _service.GetPurchasePlansAsync();

        ViewBag.OwnedSpots =
            await _service.GetAvailableOwnedSpotsAsync();

        return View("Form", new MembershipPurchaseViewModel());
    }

    // 3. Purchase Membership - POST
    [HttpPost]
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
                    "Membership created. Payment is pending.";

                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error);
        }

        ViewBag.Vehicles =
            await _service.GetPurchaseVehiclesAsync();

        ViewBag.MembershipPlans =
            await _service.GetPurchasePlansAsync();

        ViewBag.OwnedSpots =
            await _service.GetAvailableOwnedSpotsAsync();

        return View("Form", model);
    }

    // 4. Reserved Parking Spot List
    [HttpGet]
    public async Task<IActionResult> ReservedSpots()
    {
        var spots = await _service.GetReservedSpotsAsync();

        ViewBag.TotalSpots = spots.Count;

        ViewBag.AssignedSpots =
            spots.Count(x => x.IsAssigned);

        ViewBag.UnassignedSpots =
            spots.Count(x => !x.IsAssigned);

        return View(spots);
    }

    // 5. Membership Details
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var membership =
            await _service.GetMembershipByIdAsync(id);

        if (membership == null)
        {
            return NotFound();
        }

        return View(membership);
    }

    // 6. Membership Renewal - POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Renew(int id)
    {
        string? userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var error = await _service.RenewMembershipAsync(
            id, userId);

        if (error != null)
        {
            TempData["Error"] = error;

            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Success"] =
            "Membership renewed. Payment is pending.";

        return RedirectToAction(nameof(Index));
    }

    // 7. Membership Cancellation - POST
    [HttpPost]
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

        var error = await _service.CancelMembershipAsync(
            id, reason, userId);

        if (error != null)
        {
            TempData["Error"] = error;

            return RedirectToAction(nameof(Details), new { id });
        }

        TempData["Success"] =
            "Membership cancelled successfully.";

        return RedirectToAction(nameof(Index));
    }

    // 8. Membership History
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

    // 9. Expiring Membership List
    [HttpGet]
    public async Task<IActionResult> Expiring()
    {
        var memberships =
            await _service.GetExpiringMembershipsAsync();

        ViewBag.TotalExpiring = memberships.Count;

        return View(memberships);
    }
}