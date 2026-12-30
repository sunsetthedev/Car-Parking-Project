// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPark.Services.Business;
using SmartPark.Models;
using SmartPark.ViewModels;


namespace SmartPark.Controllers;

[Authorize(Policy = PermissionCatalog.MembershipManage)]
public class MembershipPlansController : Controller
{
    private readonly IMembershipService _service;

    public MembershipPlansController(
        IMembershipService service)
    {
        _service = service;
    }

    public async Task<IActionResult> Index()
    {
        var plans = await _service.GetAllPlansAsync();

        return View(plans);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View("Form", new MembershipPlanViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        MembershipPlanViewModel model)
    {
        model.MembershipPlanId = 0;

        ModelState.Remove(nameof(model.MembershipPlanId));

        if (!ModelState.IsValid)
        {
            return ValidationError(model);
        }

        var error = await _service.CreatePlanAsync(model);

        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);

            return ValidationError(model);
        }

        TempData["Success"] =
            "Membership plan created successfully.";

        return SuccessResult();
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var plan = await _service.GetPlanByIdAsync(id);

        if (plan == null)
        {
            return NotFound();
        }

        return View("Form", plan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, MembershipPlanViewModel model)
    {
        if (id <= 0 || id != model.MembershipPlanId)
        {
            return BadRequest();
        }

        var existing = await _service.GetPlanByIdAsync(id);

        if (existing == null)
        {
            return NotFound();
        }

        model.IsActive = existing.IsActive;
        model.IsUsed = existing.IsUsed;

        ModelState.Remove(nameof(model.IsActive));
        ModelState.Remove(nameof(model.IsUsed));

        if (!ModelState.IsValid)
        {
            return ValidationError(model);
        }

        var error = await _service.UpdatePlanAsync(model);

        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);

            return ValidationError(model);
        }

        TempData["Success"] =
            "Membership plan updated successfully.";

        return SuccessResult();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var error = await _service.DeletePlanAsync(id);

        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] =
                "Membership plan deleted successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(
        int id, bool isActive)
    {
        var error = await _service.ChangePlanStatusAsync(
            id, isActive);

        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] = isActive
                ? "Membership plan activated successfully."
                : "Membership plan deactivated successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    private bool IsAjaxRequest()
    {
        return Request.Headers["X-Requested-With"]
            .ToString() == "XMLHttpRequest";
    }

    private IActionResult ValidationError(
        MembershipPlanViewModel model)
    {
        if (IsAjaxRequest())
        {
            var message = string.Join(" ",
                ModelState.Values
                    .SelectMany(modelStateItem => modelStateItem.Errors)
                    .Select(validationErrorItem => validationErrorItem.ErrorMessage));

            return Json(new
            {
                success = false,
                message
            });
        }

        return View("Form", model);
    }

    private IActionResult SuccessResult()
    {
        if (IsAjaxRequest())
        {
            return Json(new { success = true });
        }

        return RedirectToAction(nameof(Index));
    }
}