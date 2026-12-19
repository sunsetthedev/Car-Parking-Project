using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public interface IParkingRateService
{
    // 1. Index
    Task<List<ParkingRateViewModel>> GetAllAsync();

    // 2. Get By Id
    Task<ParkingRateViewModel?> GetByIdAsync(int id);

    // 3. Create
    Task<string?> CreateAsync(ParkingRateViewModel model);

    // 4. Update
    Task<string?> UpdateAsync(ParkingRateViewModel model);

    // 5. Soft Delete
    Task<string?> DeleteAsync(int id);

    // 6. Activate / Deactivate
    Task<string?> ChangeStatusAsync(int id, bool isActive);
}