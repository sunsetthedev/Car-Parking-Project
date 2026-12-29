// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SmartPark.Services.Business;
using SmartPark.ViewModels;
using SmartPark.Models;

namespace SmartPark.Controllers;

[Authorize(Policy = PermissionCatalog.ParkingLayoutManage)]
public class ParkingZonesController : Controller
{
    private readonly IParkingZoneService _service;
    private readonly ParkingLayoutService _layoutService;

    public ParkingZonesController(
        IParkingZoneService service,
        ParkingLayoutService layoutService)
    {
        _service = service;
        _layoutService = layoutService;
    }

    // 1. Index
    public async Task<IActionResult> Index()
    {
        var zones = await _service.GetAllAsync();

        ViewBag.Floors = await _service.GetFloorsAsync();

        return View(zones);
    }

    // 2. Create GET
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Floors = await _service.GetFloorsAsync();

        return View("Form", new ParkingZoneViewModel());
    }

    [HttpGet]
    public async Task<IActionResult> QuickSetup()
    {
        ViewBag.Floors = await _service.GetFloorsAsync();
        return View(new ParkingLayoutViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickSetup(
        ParkingLayoutViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Floors = await _service.GetFloorsAsync();
            return View(model);
        }

        var error = await _layoutService.CreateAsync(model, cancellationToken);
        if (error is not null)
        {
            ModelState.AddModelError(string.Empty, error);
            ViewBag.Floors = await _service.GetFloorsAsync();
            return View(model);
        }

        TempData["Success"] =
            $"Created {model.ZoneCount} zones and {model.ZoneCount * model.SpotsPerZone} parking spots.";
        return RedirectToAction(nameof(Index));
    }

    // 3. Create POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ParkingZoneViewModel model)
    {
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

            ViewBag.Floors = await _service.GetFloorsAsync();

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

            ViewBag.Floors = await _service.GetFloorsAsync();

            return View("Form", model);
        }

        TempData["Success"] =
            "Parking zone created successfully.";

        if (IsAjaxRequest())
        {
            return Json(new { success = true });
        }

        return RedirectToAction(nameof(Index));
    }

    // 4. Edit GET
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var zone = await _service.GetByIdAsync(id);

        if (zone == null)
        {
            return NotFound();
        }

        ViewBag.Floors = await _service.GetFloorsAsync(
            zone.ParkingFloorId);

        return View("Form", zone);
    }

    // 5. Edit POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, ParkingZoneViewModel model)
    {
        if (id != model.ParkingZoneId)
        {
            return BadRequest();
        }

        var zone = await _service.GetByIdAsync(id);

        if (zone == null)
        {
            return NotFound();
        }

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

            ViewBag.Floors = await _service.GetFloorsAsync(
                zone.ParkingFloorId);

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

            ViewBag.Floors = await _service.GetFloorsAsync(
                zone.ParkingFloorId);

            return View("Form", model);
        }

        TempData["Success"] =
            "Parking zone updated successfully.";

        if (IsAjaxRequest())
        {
            return Json(new { success = true });
        }

        return RedirectToAction(nameof(Index));
    }

    // 6. Change Status
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id)
    {
        var error = await _service.ChangeStatusAsync(id);

        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] =
                "Parking zone status updated successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // 7. Soft Delete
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
                "Parking zone deleted successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // 8. Check AJAX request
    private bool IsAjaxRequest()
    {
        return Request.Headers["X-Requested-With"]
            == "XMLHttpRequest";
    }

    // 9. Get validation error message
    private string GetValidationMessage()
    {
        var errors = ModelState.Values
            .SelectMany(modelStateItem => modelStateItem.Errors)
            .Select(validationErrorItem => validationErrorItem.ErrorMessage)
            .Where(messageItem => !string.IsNullOrWhiteSpace(messageItem));

        string message = string.Join(" ", errors);

        return string.IsNullOrWhiteSpace(message)
            ? "Please check your input."
            : message;
    }
}