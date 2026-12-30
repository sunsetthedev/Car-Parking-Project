// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPark.Services.Business;
using SmartPark.ViewModels;
using SmartPark.Models;

namespace SmartPark.Controllers;

[Authorize(Policy = PermissionCatalog.ParkingLayoutManage)]
public class ParkingFloorsController : Controller
{
    private readonly IParkingFloorService _service;

    public ParkingFloorsController(
        IParkingFloorService service)
    {
        _service = service;
    }

    // 1. Index
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var floors = await _service.GetAllAsync();

        ViewBag.AvailableSpots =
            floors.Sum(floorItem => floorItem.AvailableSpots);

        ViewBag.NotAvailableSpots =
            floors.Sum(floorItem => floorItem.NotAvailableSpots);

        return View(floors);
    }

    // 2. Create GET
    [HttpGet]
    public IActionResult Create()
    {
        return View(new ParkingFloorViewModel());
    }

    // 3. Create POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        ParkingFloorViewModel model)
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

            return View(model);
        }

        string? error = await _service.CreateAsync(model);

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

            return View(model);
        }

        TempData["Success"] =
            "Parking floor created successfully.";

        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true
            });
        }

        return RedirectToAction(nameof(Index));
    }

    // 4. Edit GET
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _service.GetByIdAsync(id);

        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    // 5. Edit POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        ParkingFloorViewModel model)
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

            return View(model);
        }

        string? error = await _service.UpdateAsync(model);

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

            return View(model);
        }

        TempData["Success"] =
            "Parking floor updated successfully.";

        if (IsAjaxRequest())
        {
            return Json(new
            {
                success = true
            });
        }

        return RedirectToAction(nameof(Index));
    }

    // 6. Change Status POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id)
    {
        string? error =
            await _service.ChangeStatusAsync(id);

        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] =
                "Parking floor status changed successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // 7. Delete POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        string? error = await _service.DeleteAsync(id);

        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] =
                "Parking floor deleted successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    // 8. Check AJAX Request
    private bool IsAjaxRequest()
    {
        return Request.Headers["X-Requested-With"]
            == "XMLHttpRequest";
    }

    // 9. Get Validation Message
    private string GetValidationMessage()
    {
        var errors = ModelState.Values
            .SelectMany(modelStateItem => modelStateItem.Errors)
            .Select(validationErrorItem =>
                string.IsNullOrWhiteSpace(validationErrorItem.ErrorMessage)
                    ? "Invalid input."
                    : validationErrorItem.ErrorMessage);

        return string.Join(" ", errors);
    }
}