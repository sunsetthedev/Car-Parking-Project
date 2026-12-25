using Car_Parking_Project.Interfaces;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;

namespace Car_Parking_Project.Services;

public class DriverService : IDriverService
{
    private readonly SmartParkBusinessDbContext _db;
    public DriverService(SmartParkBusinessDbContext db) => _db = db;

    public async Task<IReadOnlyList<Driver>> GetAllAsync(string? search = null)
    {
        var query = _db.Drivers.AsNoTracking().Include(x => x.VehicleDrivers)
            .ThenInclude(x => x.Vehicle).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.DriverName.Contains(term) || x.LicenseNumber.Contains(term) ||
                x.PhoneNumber.Contains(term) || x.VehicleDrivers.Any(vd => vd.Vehicle != null && vd.Vehicle.PlateNumber.Contains(term)));
        }
        return await query.OrderByDescending(x => x.DriverId).ToListAsync();
    }

    public Task<Driver?> GetByIdAsync(int id) => _db.Drivers.AsNoTracking()
        .Include(x => x.VehicleDrivers).ThenInclude(x => x.Vehicle)
        .FirstOrDefaultAsync(x => x.DriverId == id);

    public async Task<Driver> CreateAsync(Driver driver)
    {
        driver.LicenseNumber = driver.LicenseNumber.Trim().ToUpperInvariant();
        driver.CreatedAt = DateTime.UtcNow;
        _db.Drivers.Add(driver);
        await _db.SaveChangesAsync();
        return driver;
    }

    public async Task<bool> UpdateAsync(Driver driver)
    {
        var existing = await _db.Drivers.FirstOrDefaultAsync(x => x.DriverId == driver.DriverId);
        if (existing == null) return false;
        existing.DriverName = driver.DriverName.Trim();
        existing.NRCNumber = driver.NRCNumber?.Trim();
        existing.PhoneNumber = driver.PhoneNumber.Trim();
        existing.Email = driver.Email?.Trim();
        existing.LicenseNumber = driver.LicenseNumber.Trim().ToUpperInvariant();
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SoftDeleteAsync(int id)
    {
        var existing = await _db.Drivers.FirstOrDefaultAsync(x => x.DriverId == id);
        if (existing == null) return false;
        existing.DeletedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;
        var links = await _db.VehicleDrivers.Where(x => x.DriverId == id).ToListAsync();
        foreach (var link in links) { link.DeletedAt = DateTime.UtcNow; link.UpdatedAt = DateTime.UtcNow; }
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AssignVehicleAsync(int driverId, int vehicleId, bool isPrimary)
    {
        if (!await _db.Drivers.AnyAsync(x => x.DriverId == driverId) ||
            !await _db.Vehicles.AnyAsync(x => x.VehicleId == vehicleId)) return false;

        await using var tx = await _db.Database.BeginTransactionAsync();
        var existing = await _db.VehicleDrivers.IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.DriverId == driverId && x.VehicleId == vehicleId);
        if (existing == null)
        {
            existing = new VehicleDriver { DriverId = driverId, VehicleId = vehicleId, CreatedAt = DateTime.UtcNow };
            _db.VehicleDrivers.Add(existing);
        }
        else if (existing.DeletedAt != null)
        {
            existing.DeletedAt = null;
            existing.UpdatedAt = DateTime.UtcNow;
        }

        if (isPrimary)
        {
            var otherPrimary = await _db.VehicleDrivers.Where(x => x.VehicleId == vehicleId && x.IsPrimary).ToListAsync();
            foreach (var link in otherPrimary) { link.IsPrimary = false; link.UpdatedAt = DateTime.UtcNow; }
            await _db.SaveChangesAsync();
        }
        existing.IsPrimary = isPrimary || existing.IsPrimary;
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }

    public async Task<bool> RemoveVehicleAsync(int driverId, int vehicleId)
    {
        var link = await _db.VehicleDrivers.FirstOrDefaultAsync(x => x.DriverId == driverId && x.VehicleId == vehicleId);
        if (link == null) return false;
        link.DeletedAt = DateTime.UtcNow;
        link.UpdatedAt = DateTime.UtcNow;
        link.IsPrimary = false;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SetPrimaryVehicleAsync(int driverId, int vehicleId)
    {
        var selected = await _db.VehicleDrivers.FirstOrDefaultAsync(x => x.DriverId == driverId && x.VehicleId == vehicleId);
        if (selected == null) return false;
        var links = await _db.VehicleDrivers.Where(x => x.VehicleId == vehicleId && x.IsPrimary).ToListAsync();
        foreach (var link in links) { link.IsPrimary = false; link.UpdatedAt = DateTime.UtcNow; }
        await _db.SaveChangesAsync();
        selected.IsPrimary = true;
        selected.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }
}
