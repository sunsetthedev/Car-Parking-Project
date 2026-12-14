using Car_Parking_Project.Interfaces;
using Car_Parking_Project.Models;
using Car_Parking_Project.Services;
using Car_Parking_Project.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Car_Parking_Project.Controllers;

[Authorize(Roles = "Admin,Staff")]
public class ParkingSessionsController : Controller
{
    private readonly IParkingSessionService _sessions;
    private readonly UserManager<ApplicationUser> _userManager;

    public ParkingSessionsController(IParkingSessionService sessions, UserManager<ApplicationUser> userManager)
    {
        _sessions = sessions;
        _userManager = userManager;
    }

    [HttpGet, Authorize(Roles = "Staff")]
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
            if (!verification.VehicleFound)
                ViewBag.LookupMessage = "New walk-in vehicle. It will be added automatically when the entry is confirmed.";
            else if (!model.Drivers.Any())
                ViewBag.LookupMessage = "No active driver is assigned. Driver selection is optional; Staff can continue after checking the vehicle plate.";
        }
        return View(model);
    }

    [HttpPost, Authorize(Roles = "Staff"), ValidateAntiForgeryToken]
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
            var session = await _sessions.EnterAsync(model.PlateNumber, model.DriverId, userId);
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
    }

    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Ticket(int id)
    {
        var ticket = await _sessions.GetTicketAsync(id);
        return ticket == null ? NotFound() : View(ticket);
    }

    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> Active()
    {
        return View(await _sessions.GetActiveParkingAsync());
    }

    [HttpGet, Authorize(Roles = "Staff")]
    public async Task<IActionResult> Exit(string? search)
    {
        ViewBag.Search = search;
        if (string.IsNullOrWhiteSpace(search)) return View(model: null);
        var model = await _sessions.FindActiveAsync(search);
        if (model == null) ViewBag.LookupMessage = "No active parking session matches that plate or ticket number.";
        return View(model);
    }

    [HttpPost, Authorize(Roles = "Staff"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmExit(int sessionId)
    {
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
            TempData["Error"] = "Parking fee has not been calculated yet. Complete the Member 4 fee calculation first.";
            return RedirectToAction(nameof(Exit), new { search = session.TicketNumber });
        }
        if (session.ParkingFee.Value > 0 && !session.IsPaymentCompleted)
        {
            TempData["Error"] = "Payment has not been recorded as Paid. Complete the Member 4 payment first.";
            return RedirectToAction(nameof(Exit), new { search = session.TicketNumber });
        }
        var completed = await _sessions.CompleteExitAsync(sessionId, userId);
        if (!completed)
        {
            TempData["Error"] = "The active parking session could not be completed. Refresh the page and try again.";
            return RedirectToAction(nameof(Active));
        }
        TempData["Success"] = "Payment verified, vehicle exit recorded and parking spot released.";
        return RedirectToAction(nameof(History));
    }

    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> History(string? search)
    {
        ViewData["Search"] = search;
        return View(await _sessions.GetHistoryAsync(search));
    }

    [HttpGet, Authorize(Roles = "Staff")]
    public async Task<IActionResult> TransferSpot(int id)
    {
        var model = await _sessions.GetTransferFormAsync(id);
        return model == null ? NotFound() : View(model);
    }

    [HttpPost, Authorize(Roles = "Staff"), ValidateAntiForgeryToken]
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

    [Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> TransferHistory(int id)
    {
        ViewBag.SessionId = id;
        return View(await _sessions.GetTransferHistoryAsync(id));
    }

    [HttpGet, Authorize(Roles = "Admin,Staff")]
    public async Task<IActionResult> LostTicket(string? search)
    {
        ViewBag.Search = search;
        if (string.IsNullOrWhiteSpace(search)) return View(model: null);
        var model = await _sessions.FindActiveAsync(search);
        if (model == null) ViewBag.LookupMessage = "No active session was found for that plate or ticket number.";
        return View(model);
    }

    [HttpPost, Authorize(Roles = "Staff"), ValidateAntiForgeryToken]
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

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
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
