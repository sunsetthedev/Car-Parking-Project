using Car_Parking_Project.Interfaces;
using Car_Parking_Project.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Models.Business;
using SmartPark.Models;

namespace Car_Parking_Project.Controllers;

[Authorize(Policy = PermissionCatalog.CustomerManage)]
public class CustomersController : Controller
{
    private readonly ICustomerService _customers;
    public CustomersController(ICustomerService customers) => _customers = customers;

    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10)
    {
        ViewData["Search"] = search;
        ViewData["PageSize"] = pageSize;
        return View(await _customers.GetPagedAsync(search, page, pageSize));
    }

    [HttpGet]
    public IActionResult Register() => View(new CustomerRegistrationViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(CustomerRegistrationViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var customer = await _customers.CreateAsync(new Customer
            {
                CustomerName = model.CustomerName,
                NRCNumber = model.NRCNumber,
                PhoneNumber = model.PhoneNumber,
                Email = model.Email,
                Address = model.Address
            });
            TempData["Success"] = $"Customer registered. Member number: {customer.MemberNumber}";
            return RedirectToAction(nameof(Details), new { id = customer.CustomerId });
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "The customer could not be saved. Check the phone number and database constraints.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var customer = await _customers.GetByIdAsync(id);
        if (customer == null) return NotFound();
        return View(new CustomerRegistrationViewModel
        {
            CustomerId = customer.CustomerId,
            MemberNumber = customer.MemberNumber,
            CustomerName = customer.CustomerName,
            NRCNumber = customer.NRCNumber,
            PhoneNumber = customer.PhoneNumber,
            Email = customer.Email,
            Address = customer.Address
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CustomerRegistrationViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var updated = await _customers.UpdateAsync(new Customer
        {
            CustomerId = model.CustomerId,
            CustomerName = model.CustomerName,
            NRCNumber = model.NRCNumber,
            PhoneNumber = model.PhoneNumber,
            Email = model.Email,
            Address = model.Address
        });
        if (!updated) return NotFound();
        TempData["Success"] = "Customer information updated.";
        return RedirectToAction(nameof(Details), new { id = model.CustomerId });
    }

    public async Task<IActionResult> Details(int id)
    {
        var customer = await _customers.GetByIdAsync(id);
        return customer == null ? NotFound() : View(customer);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _customers.SoftDeleteAsync(id)) return NotFound();
        TempData["Success"] = "Customer archived. Historical records have been kept.";
        return RedirectToAction(nameof(Index));
    }
}
