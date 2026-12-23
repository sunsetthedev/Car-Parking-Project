using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public interface IParkingFloorService
{
    Task<List<ParkingFloorViewModel>> GetAllAsync();

    Task<ParkingFloorViewModel?> GetByIdAsync(int id);

    Task<string?> CreateAsync(ParkingFloorViewModel model);

    Task<string?> UpdateAsync(ParkingFloorViewModel model);

    Task<string?> ChangeStatusAsync(int id);

    Task<string?> DeleteAsync(int id);
}