using Microsoft.AspNetCore.Mvc.Rendering;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public interface IParkingZoneService
{
    Task<List<ParkingZoneViewModel>> GetAllAsync();

    Task<ParkingZoneViewModel?> GetByIdAsync(int id);

    Task<List<SelectListItem>> GetFloorsAsync(
        int? currentFloorId = null);

    Task<string?> CreateAsync(ParkingZoneViewModel model);

    Task<string?> UpdateAsync(ParkingZoneViewModel model);

    Task<string?> ChangeStatusAsync(int id);

    Task<string?> DeleteAsync(int id);
}