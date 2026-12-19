using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SmartPark.Services.Business;
using SmartPark.ViewModels;

namespace SmartPark.Controllers;

[Authorize(Roles = "Admin")]
public class MembershipPlansController : Controller
{
    private readonly IMembershipService _service;

    public MembershipPlansController(
        IMembershipService service)
    {
        _service = service;
    }

    // 1. Index
    public async Task<IActionResult> Index()
    {
        var plans = await _service.GetAllPlansAsync();

        return View(plans);
    }

    // 2. Create GET
    [HttpGet]
    public IActionResult Create()
    {
        return View("Form", new MembershipPlanViewModel());
    }

    // 3. Create POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        MembershipPlanViewModel model)
    {
        model.MembershipPlanId = 0;

        ModelState.Remove(nameof(model.MembershipPlanId));

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var error = await _service.CreatePlanAsync(model);

        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);

            return View("Form", model);
        }

        TempData["Success"] =
            "Membership plan created successfully.";

        return RedirectToAction(nameof(Index));
    }

    // 4. Edit GET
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

    // 5. Edit POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, MembershipPlanViewModel model)
    {
        if (id <= 0 || id != model.MembershipPlanId)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var error = await _service.UpdatePlanAsync(model);

        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);

            return View("Form", model);
        }

        TempData["Success"] =
            "Membership plan updated successfully.";

        return RedirectToAction(nameof(Index));
    }

    // 6. Soft Delete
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
}