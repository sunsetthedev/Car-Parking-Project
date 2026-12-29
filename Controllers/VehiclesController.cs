
using Car_Parking_Project.Interfaces;
using Car_Parking_Project.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.Models;

namespace Car_Parking_Project.Controllers;

[Authorize(Policy = PermissionCatalog.VehicleManage)]
public class VehiclesController(
    IVehicleService vehicles,
    SmartParkBusinessDbContext db) : Controller
{
    private readonly IVehicleService _vehicles = vehicles;
    private readonly SmartParkBusinessDbContext _db = db;

    // GET: Vehicles
    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;

        return View(await _vehicles.GetAllAsync(search));
    }

    // GET: Vehicles/Create
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var viewModel = new VehicleViewModel();

        await LoadCustomersAsync(viewModel);

        return View(viewModel);
    }

    // POST: Vehicles/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VehicleViewModel viewModel)
    {
        if (!ModelState.IsValid)
        {
            await LoadCustomersAsync(viewModel);

            return View(viewModel);
        }

        try
        {
            var vehicle = await _vehicles.CreateAsync(ToVehicle(viewModel));

            TempData["Success"] = "Vehicle registered successfully.";

            return RedirectToAction(
                nameof(Details),
                new { id = vehicle.VehicleId });
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                nameof(viewModel.PlateNumber),
                "This plate number may already be registered.");

            await LoadCustomersAsync(viewModel);

            return View(viewModel);
        }
    }

    // GET: Vehicles/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vehicle = await _vehicles.GetByIdAsync(id);

        if (vehicle == null)
        {
            return NotFound();
        }

        var viewModel = new VehicleViewModel
        {
            VehicleId = vehicle.VehicleId,
            CustomerId = vehicle.CustomerId,
            PlateNumber = vehicle.PlateNumber,
            VehicleType = vehicle.VehicleType,
            Brand = vehicle.Brand,
            Model = vehicle.Model,
            Color = vehicle.Color,
            CustomerName = vehicle.Customer?.CustomerName
        };

        await LoadCustomersAsync(viewModel);

        return View(viewModel);
    }

    // POST: Vehicles/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(VehicleViewModel viewModel)
    {
        if (!ModelState.IsValid)
        {
            await LoadCustomersAsync(viewModel);

            return View(viewModel);
        }

        try
        {
            if (!await _vehicles.UpdateAsync(ToVehicle(viewModel)))
            {
                return NotFound();
            }

            TempData["Success"] = "Vehicle information updated.";

            return RedirectToAction(
                nameof(Details),
                new { id = viewModel.VehicleId });
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                nameof(viewModel.PlateNumber),
                "This plate number is already in use.");

            await LoadCustomersAsync(viewModel);

            return View(viewModel);
        }
    }

    // GET: Vehicles/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var vehicle = await _vehicles.GetByIdAsync(id);

        return vehicle == null
            ? NotFound()
            : View(vehicle);
    }

    // POST: Vehicles/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _vehicles.SoftDeleteAsync(id))
        {
            return NotFound();
        }

        TempData["Success"] =
            "Vehicle archived. Historical parking sessions have been kept.";

        return RedirectToAction(nameof(Index));
    }

    // Convert ViewModel to Vehicle Entity
    private static Vehicle ToVehicle(VehicleViewModel viewModel)
    {
        return new Vehicle
        {
            VehicleId = viewModel.VehicleId,
            CustomerId = viewModel.CustomerId,
            PlateNumber = viewModel.PlateNumber,
            VehicleType = viewModel.VehicleType,
            Brand = viewModel.Brand,
            Model = viewModel.Model,
            Color = viewModel.Color
        };
    }

    // Load Customer Dropdown
    private async Task LoadCustomersAsync(VehicleViewModel viewModel)
    {
        viewModel.Customers = await _db.Customers
            .AsNoTracking()
            .OrderBy(x => x.CustomerName)
            .Select(x => new SelectListItem(
                x.MemberNumber + " — " + x.CustomerName,
                x.CustomerId.ToString()))
            .ToListAsync();
    }
}
