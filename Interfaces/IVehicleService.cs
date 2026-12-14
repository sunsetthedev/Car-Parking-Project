using Car_Parking_Project.Models;

namespace Car_Parking_Project.Interfaces;

public interface IVehicleService
{
    Task<IReadOnlyList<Vehicle>> GetAllAsync(string? search = null);
    Task<Vehicle?> GetByIdAsync(int id);
    Task<Vehicle?> GetByPlateAsync(string plateNumber);
    Task<Vehicle> CreateAsync(Vehicle vehicle);
    Task<bool> UpdateAsync(Vehicle vehicle);
    Task<bool> SoftDeleteAsync(int id);
}
