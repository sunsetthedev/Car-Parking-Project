using Car_Parking_Project.Models;

namespace Car_Parking_Project.Interfaces;

public interface IDriverService
{
    Task<IReadOnlyList<Driver>> GetAllAsync(string? search = null);
    Task<Driver?> GetByIdAsync(int id);
    Task<Driver> CreateAsync(Driver driver);
    Task<bool> UpdateAsync(Driver driver);
    Task<bool> SoftDeleteAsync(int id);
    Task<bool> AssignVehicleAsync(int driverId, int vehicleId, bool isPrimary);
    Task<bool> RemoveVehicleAsync(int driverId, int vehicleId);
    Task<bool> SetPrimaryVehicleAsync(int driverId, int vehicleId);
}
