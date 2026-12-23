using Microsoft.AspNetCore.Mvc.Rendering;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public interface IParkingSpotService
{
    Task<List<ParkingSpotViewModel>> GetAllAsync();

    Task<ParkingSpotViewModel?> GetByIdAsync(int id);

    Task<string?> CreateAsync(
        ParkingSpotViewModel model);

    Task<string?> UpdateAsync(
        ParkingSpotViewModel model);

    Task<string?> DeleteAsync(int id);

    Task<List<SelectListItem>> GetZonesAsync(
        int? currentZoneId = null);

    Task<string?> SetMaintenanceAsync(
        int id, bool isMaintenance);

    Task<string?> ChangeAvailabilityAsync(int id);
}