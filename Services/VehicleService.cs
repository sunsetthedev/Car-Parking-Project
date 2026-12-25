using Car_Parking_Project.Interfaces;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;

namespace Car_Parking_Project.Services;

public class VehicleService : IVehicleService
{
    private readonly SmartParkBusinessDbContext _db;
    public VehicleService(SmartParkBusinessDbContext db) => _db = db;

    public async Task<IReadOnlyList<Vehicle>> GetAllAsync(string? search = null)
    {
        var query = _db.Vehicles.AsNoTracking().Include(x => x.Customer)
            .Include(x => x.VehicleDrivers).ThenInclude(x => x.Driver).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.PlateNumber.Contains(term) ||
                (x.Brand != null && x.Brand.Contains(term)) ||
                (x.Model != null && x.Model.Contains(term)) ||
                (x.Customer != null && x.Customer.CustomerName.Contains(term)));
        }
        return await query.OrderByDescending(x => x.VehicleId).ToListAsync();
    }

    public Task<Vehicle?> GetByIdAsync(int id) => _db.Vehicles.AsNoTracking()
        .Include(x => x.Customer)
        .Include(x => x.VehicleDrivers).ThenInclude(x => x.Driver)
        .FirstOrDefaultAsync(x => x.VehicleId == id);

    public Task<Vehicle?> GetByPlateAsync(string plateNumber)
    {
        var normalized = plateNumber.Trim().ToUpper();
        return _db.Vehicles.AsNoTracking().Include(x => x.Customer)
            .FirstOrDefaultAsync(x => x.PlateNumber.ToUpper() == normalized);
    }

    public async Task<Vehicle> CreateAsync(Vehicle vehicle)
    {
        vehicle.PlateNumber = vehicle.PlateNumber.Trim().ToUpperInvariant();
        vehicle.CreatedAt = DateTime.UtcNow;
        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync();
        return vehicle;
    }

    public async Task<bool> UpdateAsync(Vehicle vehicle)
    {
        var existing = await _db.Vehicles.FirstOrDefaultAsync(x => x.VehicleId == vehicle.VehicleId);
        if (existing == null) return false;
        existing.CustomerId = vehicle.CustomerId;
        existing.PlateNumber = vehicle.PlateNumber.Trim().ToUpperInvariant();
        existing.VehicleType = vehicle.VehicleType?.Trim();
        existing.Brand = vehicle.Brand?.Trim();
        existing.Model = vehicle.Model?.Trim();
        existing.Color = vehicle.Color?.Trim();
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SoftDeleteAsync(int id)
    {
        var existing = await _db.Vehicles.FirstOrDefaultAsync(x => x.VehicleId == id);
        if (existing == null) return false;
        existing.DeletedAt = DateTime.UtcNow;
        existing.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }
}
