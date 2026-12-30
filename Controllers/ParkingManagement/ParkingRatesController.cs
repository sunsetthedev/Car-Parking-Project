// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SmartPark.Services.Business;
using SmartPark.ViewModels;
using SmartPark.Models;

namespace SmartPark.Controllers;

[Authorize(Policy = PermissionCatalog.ParkingLayoutManage)]
public class ParkingRatesController : Controller
{
    private readonly IParkingRateService _service;

    public ParkingRatesController(
        IParkingRateService service)
    {
        _service = service;
    }

    // 1. Index
    public async Task<IActionResult> Index()
    {
        var rates = await _service.GetAllAsync();

        return View(rates);
    }

    // 2. Create GET
    [HttpGet]
    public IActionResult Create()
    {
        return View("Form", new ParkingRateViewModel());
    }

    // 3. Create POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ParkingRateViewModel model)
    {
        model.ParkingRateId = 0;

        ModelState.Remove(nameof(model.ParkingRateId));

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

            return View("Form", model);
        }

        TempData["Success"] =
            "Parking rate created successfully.";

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
        var rate = await _service.GetByIdAsync(id);

        if (rate == null)
        {
            return NotFound();
        }

        return View("Form", rate);
    }

    // 5. Edit POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, ParkingRateViewModel model)
    {
        if (id <= 0 || id != model.ParkingRateId)
        {
            return BadRequest();
        }

        var existingRate = await _service.GetByIdAsync(id);

        if (existingRate == null)
        {
            return NotFound();
        }

        // Preserve existing status and usage information
        model.IsActive = existingRate.IsActive;
        model.IsUsed = existingRate.IsUsed;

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

            return View("Form", model);
        }

        TempData["Success"] =
            "Parking rate updated successfully.";

        if (IsAjaxRequest())
        {
            return Json(new { success = true });
        }

        return RedirectToAction(nameof(Index));
    }

    // 6. Soft Delete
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
                "Parking rate deleted successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // 7. Activate / Deactivate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(
        int id, bool isActive)
    {
        var error = await _service.ChangeStatusAsync(
            id, isActive);

        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] = isActive
                ? "Parking rate activated successfully."
                : "Parking rate deactivated successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Check AJAX request
    private bool IsAjaxRequest()
    {
        return Request.Headers["X-Requested-With"]
            == "XMLHttpRequest";
    }

    // Get validation messages
    private string GetValidationMessage()
    {
        var errors = ModelState.Values
            .SelectMany(modelStateItem => modelStateItem.Errors)
            .Select(validationErrorItem => string.IsNullOrWhiteSpace(validationErrorItem.ErrorMessage)
                ? "Please enter a valid value."
                : validationErrorItem.ErrorMessage);

        return string.Join(" ", errors);
    }
}