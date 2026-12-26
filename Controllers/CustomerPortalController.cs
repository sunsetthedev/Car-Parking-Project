using System.Security.Claims;
using Car_Parking_Project.Interfaces;
using Car_Parking_Project.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models;
using SmartPark.Models.Business;
using SmartPark.Services.Business;
using SmartPark.ViewModels;

namespace SmartPark.Controllers;

[Authorize(Roles = "Customer")]
public sealed class CustomerPortalController(
    UserManager<User> userManager,
    SmartParkBusinessDbContext businessDbContext,
    ICustomerService customerService,
    IMembershipService membershipService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customer = await GetCustomerAsync();
        if (customer is null)
            return CompleteCustomerProfile();

        var vehicles = await businessDbContext.Vehicles
            .AsNoTracking()
            .Where(vehicle =>
                vehicle.CustomerId == customer.CustomerId &&
                vehicle.DeletedAt == null)
            .OrderBy(vehicle => vehicle.PlateNumber)
            .ToListAsync();

        return View(new CustomerPortalViewModel
        {
            Vehicles = vehicles,
            Memberships = await membershipService.GetCustomerMembershipsAsync(customer.Email!)
        });
    }

    [HttpGet]
    public IActionResult AddVehicle() => View(new CustomerVehicleViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVehicle(CustomerVehicleViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var customer = await GetCustomerAsync();
        if (customer is null)
            return CompleteCustomerProfile();

        var plateNumber = viewModel.PlateNumber.Trim();
        var plateInUse = await businessDbContext.Vehicles
            .AnyAsync(vehicle => vehicle.PlateNumber == plateNumber);

        if (plateInUse)
        {
            ModelState.AddModelError(
                nameof(viewModel.PlateNumber),
                "This license plate is already registered.");
            return View(viewModel);
        }

        businessDbContext.Vehicles.Add(new Vehicle
        {
            CustomerId = customer.CustomerId,
            PlateNumber = plateNumber,
            VehicleType = viewModel.VehicleType?.Trim(),
            Brand = viewModel.Brand?.Trim(),
            Model = viewModel.Model?.Trim(),
            Color = viewModel.Color?.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        try
        {
            await businessDbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                nameof(viewModel.PlateNumber),
                "The vehicle could not be saved. The license plate may already be registered.");
            return View(viewModel);
        }

        TempData["Success"] = "Vehicle added to your account.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Join()
    {
        var customer = await GetCustomerAsync();
        if (customer is null)
            return CompleteCustomerProfile();

        ViewBag.Vehicles = await membershipService.GetCustomerVehiclesAsync(customer.Email!);
        ViewBag.Plans = await membershipService.GetPurchasePlansAsync();
        ViewBag.PlanTypes = (await membershipService.GetAllPlansAsync())
            .Where(plan => plan.IsActive)
            .ToDictionary(plan => plan.MembershipPlanId, plan => plan.MembershipType);
        ViewBag.OwnedSpots = await membershipService.GetAvailableOwnedSpotsAsync();
        var paymentMethods = await membershipService.GetCustomerPaymentMethodsAsync();
        ViewBag.PaymentMethods = paymentMethods;
        return View(new MembershipPurchaseViewModel
        {
            PaymentMethodId = int.TryParse(paymentMethods.FirstOrDefault()?.Value, out var paymentMethodId)
                ? paymentMethodId
                : null
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(MembershipPurchaseViewModel model)
    {
        var customer = await GetCustomerAsync();
        if (customer is null)
            return NotFound("Customer profile was not found. Contact SmartPark staff.");

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        if (ModelState.IsValid)
        {
            var error = await membershipService.CreateMembershipAsync(
                model,
                userId,
                customer.Email);

            if (error is null)
            {
                TempData["Success"] =
                    "Membership requested with Cash payment. Pay the cashier to activate your plan.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error);
        }

        ViewBag.Vehicles = await membershipService.GetCustomerVehiclesAsync(customer.Email!);
        ViewBag.Plans = await membershipService.GetPurchasePlansAsync();
        ViewBag.PlanTypes = (await membershipService.GetAllPlansAsync())
            .Where(plan => plan.IsActive)
            .ToDictionary(plan => plan.MembershipPlanId, plan => plan.MembershipType);
        ViewBag.OwnedSpots = await membershipService.GetAvailableOwnedSpotsAsync();
        ViewBag.PaymentMethods = await membershipService.GetCustomerPaymentMethodsAsync();
        return View(model);
    }

    private async Task<Customer?> GetCustomerAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (string.IsNullOrWhiteSpace(user?.Email))
            return null;

        var customer = await businessDbContext.Customers
            .FirstOrDefaultAsync(customer =>
                customer.Email == user.Email &&
                customer.DeletedAt == null);

        if (customer is not null || string.IsNullOrWhiteSpace(user.PhoneNumber))
            return customer;

        return await customerService.CreateAsync(new Customer
        {
            CustomerName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            Email = user.Email
        });
    }

    private IActionResult CompleteCustomerProfile()
    {
        TempData["Error"] =
            "Add a phone number to your profile so SmartPark can finish setting up your customer record.";
        return RedirectToAction("EditProfile", "Account");
    }
}
