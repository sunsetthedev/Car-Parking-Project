using Car_Parking_Project.Interfaces;
using Car_Parking_Project.Services;
using Car_Parking_Project.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmartPark.Models;

namespace Car_Parking_Project.Controllers;

[Authorize]
public class ParkingSessionsController : Controller
{
    private readonly IParkingSessionService _sessions;
    private readonly UserManager<User> _userManager;

    public ParkingSessionsController(IParkingSessionService sessions, UserManager<User> userManager)
    {
        _sessions = sessions;
        _userManager = userManager;
    }

    [HttpGet, Authorize(Policy = PermissionCatalog.ParkingEntry)]
    public async Task<IActionResult> Entry(string? plate)
    {
        var model = new VehicleEntryViewModel { PlateNumber = plate?.Trim().ToUpperInvariant() ?? string.Empty };
        if (!string.IsNullOrWhiteSpace(model.PlateNumber))
        {
            model.Drivers = await _sessions.GetAssignedDriversForPlateAsync(model.PlateNumber);
            var verification = await _sessions.VerifyMembershipForPlateAsync(model.PlateNumber);
            model.VehicleFound = verification.VehicleFound;
            model.IsWalkIn = verification.IsWalkIn;
            model.MembershipStatus = verification.Status;
            model.MembershipType = verification.Type;
            model.CustomerName = verification.CustomerName;
            model.VehicleDescription = verification.VehicleDescription;
            model.AvailableSpots = verification.AvailableSpots;
            model.SpotAvailability = verification.SpotAvailability;
            if (!verification.VehicleFound)
                ViewBag.LookupMessage = "New walk-in vehicle. It will be added automatically when the entry is confirmed.";
            else if (!model.Drivers.Any())
                ViewBag.LookupMessage = "No active driver is assigned. Driver selection is optional; Staff can continue after checking the vehicle plate.";
        }
        return View(model);
    }

    [HttpPost, Authorize(Policy = PermissionCatalog.ParkingEntry), ValidateAntiForgeryToken]
    public async Task<IActionResult> Entry(VehicleEntryViewModel model)
    {
        model.PlateNumber = (model.PlateNumber ?? string.Empty).Trim().ToUpperInvariant();
        if (!ModelState.IsValid)
        {
            await ReloadEntryInformationAsync(model);
            return View(model);
        }

        try
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrWhiteSpace(userId)) return Challenge();
            var session = await _sessions.EnterAsync(
                model.PlateNumber,
                model.DriverId,
                userId,
                model.ParkingSpotId);
            TempData["Success"] = "Vehicle entry recorded and parking spot assigned.";
            return RedirectToAction(nameof(Ticket), new { id = session.ParkingSessionId });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await ReloadEntryInformationAsync(model);
            return View(model);
        }
    }

    private async Task ReloadEntryInformationAsync(VehicleEntryViewModel model)
    {
        model.Drivers = await _sessions.GetAssignedDriversForPlateAsync(model.PlateNumber);
        var verification = await _sessions.VerifyMembershipForPlateAsync(model.PlateNumber);
        model.VehicleFound = verification.VehicleFound;
        model.IsWalkIn = verification.IsWalkIn;
        model.MembershipStatus = verification.Status;
        model.MembershipType = verification.Type;
        model.CustomerName = verification.CustomerName;
        model.VehicleDescription = verification.VehicleDescription;
        model.AvailableSpots = verification.AvailableSpots;
        model.SpotAvailability = verification.SpotAvailability;
    }

    [Authorize]
    public async Task<IActionResult> Ticket(int id)
    {
        var ticket = await _sessions.GetTicketAsync(id);
        return ticket == null ? NotFound() : View(ticket);
    }

    [Authorize(Policy = PermissionCatalog.ParkingActiveView)]
    public async Task<IActionResult> Active()
    {
        return View(await _sessions.GetActiveParkingAsync());
    }

    [HttpGet, Authorize(Policy = PermissionCatalog.ParkingExit)]
    public async Task<IActionResult> Exit(string? search)
    {
        if (!User.IsInRole("Staff"))
            return Forbid();

        ViewBag.Search = search;
        if (string.IsNullOrWhiteSpace(search)) return View(model: null);
        var model = await _sessions.FindActiveAsync(search);
        if (model == null) ViewBag.LookupMessage = "No active parking session matches that plate or ticket number.";
        return View(model);
    }

    [HttpPost, Authorize(Policy = PermissionCatalog.ParkingExit), ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmExit(int sessionId)
    {
        if (!User.IsInRole("Staff"))
            return Forbid();

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var session = await _sessions.GetTicketAsync(sessionId);
        if (session == null)
        {
            TempData["Error"] = "The parking session could not be found or has already been closed.";
            return RedirectToAction(nameof(Active));
        }
        if (session.IsTicketLost && session.LostTicketApprovedAt == null)
        {
            TempData["Error"] = "This is a lost ticket. Admin approval is required before the vehicle can exit.";
            return RedirectToAction(nameof(Exit), new { search = session.TicketNumber });
        }
        if (!session.ParkingFee.HasValue)
        {
            TempData["Error"] = "Parking fee has not been calculated yet. Ask the Cashier to calculate it before completing exit.";
            return RedirectToAction(nameof(Exit), new { search = session.TicketNumber });
        }
        if (session.ParkingFee.Value > 0 && !session.IsPaymentCompleted)
        {
            TempData["Error"] = "Payment has not been recorded as Paid. Record the cash payment before confirming exit.";
            return RedirectToAction(nameof(Exit), new { search = session.TicketNumber });
        }
        var completed = await _sessions.CompleteExitAsync(sessionId, userId);
        if (!completed)
        {
            TempData["Error"] = "The active parking session could not be completed. Refresh the page and try again.";
            return RedirectToAction(nameof(Active));
        }
        TempData["Success"] = "Vehicle exit recorded and parking spot released.";
        return RedirectToAction(nameof(History));
    }

    [HttpPost, Authorize(Policy = PermissionCatalog.ParkingExit), ValidateAntiForgeryToken]
    public async Task<IActionResult> CalculateFee(int sessionId)
    {
        if (!User.IsInRole("Staff"))
            return Forbid();

        try
        {
            if (!await _sessions.CalculateFeeAsync(sessionId))
                TempData["Error"] = "The fee could not be calculated. The session may have closed, payment may already be recorded, or Admin approval may be required.";
            else
                TempData["Success"] = "Parking fee calculated using the session billing unit.";
        }
        catch (InvalidOperationException exception)
        {
            TempData["Error"] = exception.Message;
        }

        var session = await _sessions.GetTicketAsync(sessionId);
        return session is null
            ? RedirectToAction(nameof(Active))
            : RedirectToAction(nameof(Exit), new { search = session.TicketNumber });
    }

    [Authorize(Policy = PermissionCatalog.ParkingHistoryView)]
    public async Task<IActionResult> History(string? search)
    {
        ViewData["Search"] = search;
        return View(await _sessions.GetHistoryAsync(search));
    }

    [HttpGet, Authorize(Policy = PermissionCatalog.ParkingLayoutManage)]
    public async Task<IActionResult> TransferSpot(int id)
    {
        var model = await _sessions.GetTransferFormAsync(id);
        return model == null ? NotFound() : View(model);
    }

    [HttpPost, Authorize(Policy = PermissionCatalog.ParkingLayoutManage), ValidateAntiForgeryToken]
    public async Task<IActionResult> TransferSpot(SpotTransferViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var refreshed = await _sessions.GetTransferFormAsync(model.ParkingSessionId);
            if (refreshed == null) return NotFound();
            model.AvailableSpots = refreshed.AvailableSpots;
            model.CurrentSpotNumber = refreshed.CurrentSpotNumber;
            model.TicketNumber = refreshed.TicketNumber;
            model.PlateNumber = refreshed.PlateNumber;
            return View(model);
        }
        var transferred = await _sessions.TransferSpotAsync(model.ParkingSessionId, model.NewParkingSpotId!.Value, model.Reason);
        if (!transferred)
        {
            ModelState.AddModelError(nameof(model.NewParkingSpotId), "The selected spot is no longer available. Refresh and try another spot.");
            var refreshed = await _sessions.GetTransferFormAsync(model.ParkingSessionId);
            if (refreshed == null) return NotFound();
            model.AvailableSpots = refreshed.AvailableSpots;
            model.CurrentSpotNumber = refreshed.CurrentSpotNumber;
            return View(model);
        }
        TempData["Success"] = "Parking spot transferred. Transfer history has been recorded.";
        return RedirectToAction(nameof(Active));
    }

    [Authorize(Policy = PermissionCatalog.ParkingLayoutManage)]
    public async Task<IActionResult> TransferHistory(int id)
    {
        ViewBag.SessionId = id;
        return View(await _sessions.GetTransferHistoryAsync(id));
    }

    [HttpGet, Authorize(Policy = PermissionCatalog.ParkingExit)]
    public async Task<IActionResult> LostTicket(string? search)
    {
        ViewBag.Search = search;
        if (string.IsNullOrWhiteSpace(search)) return View(model: null);
        var model = await _sessions.FindActiveAsync(search);
        if (model == null) ViewBag.LookupMessage = "No active session was found for that plate or ticket number.";
        return View(model);
    }

    [HttpPost, Authorize(Policy = PermissionCatalog.ParkingExit), ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportLostTicket(string identifier)
    {
        if (!await _sessions.ReportLostTicketAsync(identifier))
        {
            TempData["Error"] = "The active parking session could not be found.";
        }
        else
        {
            TempData["Success"] = "Lost ticket report saved. Admin approval and the lost-ticket fee are handled according to the group workflow.";
        }
        return RedirectToAction(nameof(LostTicket), new { search = identifier });
    }

    [HttpPost, Authorize(Policy = PermissionCatalog.ParkingLayoutManage), ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveLostTicket(int sessionId)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (!await _sessions.ApproveLostTicketAsync(sessionId, userId))
            TempData["Error"] = "The lost-ticket report could not be approved.";
        else
            TempData["Success"] = "Lost-ticket report approved.";
        return RedirectToAction(nameof(Active));
    }
}
