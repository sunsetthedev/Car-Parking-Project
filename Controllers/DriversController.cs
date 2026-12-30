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

[Authorize(Policy = PermissionCatalog.CustomerManage)]
public class DriversController : Controller
{
    private readonly IDriverService _drivers;
    private readonly SmartParkBusinessDbContext _db;
    public DriversController(IDriverService drivers, SmartParkBusinessDbContext db) { _drivers = drivers; _db = db; }

    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;
        return View(await _drivers.GetAllAsync(search));
    }

    [HttpGet]
    public IActionResult Create() => View(new DriverViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DriverViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            var driver = await _drivers.CreateAsync(ToDriver(model));
            TempData["Success"] = "Driver registered successfully.";
            return RedirectToAction(nameof(Details), new { id = driver.DriverId });
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.LicenseNumber), "This driving licence number may already exist.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var driver = await _drivers.GetByIdAsync(id);
        return driver == null ? NotFound() : View(ToViewModel(driver));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(DriverViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        try
        {
            if (!await _drivers.UpdateAsync(ToDriver(model))) return NotFound();
            TempData["Success"] = "Driver information updated.";
            return RedirectToAction(nameof(Details), new { id = model.DriverId });
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.LicenseNumber), "This driving licence number is already in use.");
            return View(model);
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var driver = await _drivers.GetByIdAsync(id);
        return driver == null ? NotFound() : View(ToViewModel(driver));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _drivers.SoftDeleteAsync(id)) return NotFound();
        TempData["Success"] = "Driver archived.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> AssignVehicle(int id)
    {
        var driver = await _drivers.GetByIdAsync(id);
        if (driver == null) return NotFound();
        var model = new VehicleDriverViewModel { DriverId = id, DriverName = driver.DriverName };
        await LoadVehiclesAsync(model);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignVehicle(VehicleDriverViewModel model)
    {
        if (!ModelState.IsValid) { await LoadVehiclesAsync(model); return View(model); }
        try
        {
            if (!await _drivers.AssignVehicleAsync(model.DriverId, model.VehicleId, model.IsPrimary)) return NotFound();
            TempData["Success"] = "Driver assigned to vehicle.";
            return RedirectToAction(nameof(Details), new { id = model.DriverId });
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty, "This driver is already assigned to that vehicle.");
            await LoadVehiclesAsync(model);
            return View(model);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveVehicle(int id, int vehicleId)
    {
        await _drivers.RemoveVehicleAsync(id, vehicleId);
        TempData["Success"] = "Vehicle assignment removed.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetPrimary(int id, int vehicleId)
    {
        if (!await _drivers.SetPrimaryVehicleAsync(id, vehicleId)) return NotFound();
        TempData["Success"] = "Primary driver assignment updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private static Driver ToDriver(DriverViewModel model) => new()
    {
        DriverId = model.DriverId, DriverName = model.DriverName, NRCNumber = model.NRCNumber,
        PhoneNumber = model.PhoneNumber, Email = model.Email, LicenseNumber = model.LicenseNumber
    };

    private static DriverViewModel ToViewModel(Driver driver) => new()
    {
        DriverId = driver.DriverId, DriverName = driver.DriverName, NRCNumber = driver.NRCNumber,
        PhoneNumber = driver.PhoneNumber, Email = driver.Email, LicenseNumber = driver.LicenseNumber,
        AssignedVehicles = driver.VehicleDrivers.Where(x => x.Vehicle != null && x.DeletedAt == null)
            .Select(x => new AssignedVehicleItem { VehicleId = x.VehicleId, PlateNumber = x.Vehicle!.PlateNumber, IsPrimary = x.IsPrimary }).ToList()
    };

    private async Task LoadVehiclesAsync(VehicleDriverViewModel model)
    {
        model.Vehicles = await _db.Vehicles.AsNoTracking().OrderBy(x => x.PlateNumber)
            .Select(x => new SelectListItem(x.PlateNumber + " — " + (x.Brand ?? "Vehicle"), x.VehicleId.ToString()))
            .ToListAsync();
    }
}
