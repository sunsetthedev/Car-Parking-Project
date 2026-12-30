// Note by Thiha: Descriptive lambda parameter names for readability.

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SmartPark.Services.Business;
using SmartPark.ViewModels;
using SmartPark.Models;

namespace SmartPark.Controllers;

[Authorize(Policy = PermissionCatalog.ParkingLayoutManage)]
public class ParkingSlotsController : Controller
{
    private readonly IParkingSpotService _service;

    public ParkingSlotsController(
        IParkingSpotService service)
    {
        _service = service;
    }

    // 1. Index
    public async Task<IActionResult> Index()
    {
        var spots = await _service.GetAllAsync();

        ViewBag.Zones = await _service.GetZonesAsync();

        return View(spots);
    }

    // 2. Details
    public async Task<IActionResult> Details(int id)
    {
        var spot = await _service.GetByIdAsync(id);

        if (spot == null)
        {
            return NotFound();
        }

        return View(spot);
    }

    // 3. Create GET
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Zones = await _service.GetZonesAsync();

        return View("Form", new ParkingSpotViewModel());
    }

    // 4. Create POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ParkingSpotViewModel model)
    {
        model.ParkingSpotId = 0;

        ModelState.Remove(nameof(model.ParkingSpotId));

        if (!ModelState.IsValid)
        {
            if (IsAjaxRequest())
            {
                return Json(new
                {
                    success = false,
                    message = GetValidationMessage()
                });
            }

            ViewBag.Zones = await _service.GetZonesAsync();

            return View("Form", model);
        }

        var error = await _service.CreateAsync(model);

        if (error != null)
        {
            if (IsAjaxRequest())
            {
                return Json(new
                {
                    success = false,
                    message = error
                });
            }

            ModelState.AddModelError(string.Empty, error);

            ViewBag.Zones = await _service.GetZonesAsync();

            return View("Form", model);
        }

        TempData["Success"] =
            "Parking spot created successfully.";

        if (IsAjaxRequest())
        {
            return Json(new { success = true });
        }

        return RedirectToAction(nameof(Index));
    }

    // 5. Edit GET
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var spot = await _service.GetByIdAsync(id);

        if (spot == null)
        {
            return NotFound();
        }

        ViewBag.Zones = await _service.GetZonesAsync(
            spot.ParkingZoneId);

        return View("Form", spot);
    }

    // 6. Edit POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, ParkingSpotViewModel model)
    {
        if (id <= 0 || id != model.ParkingSpotId)
        {
            if (IsAjaxRequest())
            {
                return Json(new
                {
                    success = false,
                    message = "Invalid parking spot ID."
                });
            }

            return BadRequest();
        }

        var existingSpot = await _service.GetByIdAsync(id);

        if (existingSpot == null)
        {
            if (IsAjaxRequest())
            {
                return Json(new
                {
                    success = false,
                    message = "Parking spot not found."
                });
            }

            return NotFound();
        }

        // Preserve current status and availability
        model.SpotStatus = existingSpot.SpotStatus;
        model.IsAvailableForUse = existingSpot.IsAvailableForUse;
        model.IsZoneActive = existingSpot.IsZoneActive;
        model.IsFloorActive = existingSpot.IsFloorActive;

        if (!ModelState.IsValid)
        {
            if (IsAjaxRequest())
            {
                return Json(new
                {
                    success = false,
                    message = GetValidationMessage()
                });
            }

            ViewBag.Zones = await _service.GetZonesAsync(
                existingSpot.ParkingZoneId);

            return View("Form", model);
        }

        var error = await _service.UpdateAsync(model);

        if (error != null)
        {
            if (IsAjaxRequest())
            {
                return Json(new
                {
                    success = false,
                    message = error
                });
            }

            ModelState.AddModelError(string.Empty, error);

            ViewBag.Zones = await _service.GetZonesAsync(
                existingSpot.ParkingZoneId);

            return View("Form", model);
        }

        TempData["Success"] =
            "Parking spot updated successfully.";

        if (IsAjaxRequest())
        {
            return Json(new { success = true });
        }

        return RedirectToAction(nameof(Index));
    }

    // 7. Delete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var error = await _service.DeleteAsync(id);

        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] =
                "Parking spot deleted successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // 8. Enable / Disable
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeAvailability(int id)
    {
        var error = await _service.ChangeAvailabilityAsync(id);

        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] =
                "Parking spot availability updated successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // 9. Maintenance
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetMaintenance(
        int id, bool isMaintenance)
    {
        var error = await _service.SetMaintenanceAsync(
            id, isMaintenance);

        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] = isMaintenance
                ? "Parking spot is now under maintenance."
                : "Parking spot maintenance completed.";
        }

        return RedirectToAction(nameof(Index));
    }

    // 10. Check AJAX Request
    private bool IsAjaxRequest()
    {
        return Request.Headers["X-Requested-With"]
            == "XMLHttpRequest";
    }

    // 11. Get Validation Error Message
    private string GetValidationMessage()
    {
        var errors = ModelState.Values
            .SelectMany(modelStateItem => modelStateItem.Errors)
            .Select(validationErrorItem => string.IsNullOrWhiteSpace(validationErrorItem.ErrorMessage)
                ? "Invalid submitted value."
                : validationErrorItem.ErrorMessage)
            .ToList();

        return errors.Count > 0
            ? string.Join(" ", errors)
            : "Please check the submitted data.";
    }
}
