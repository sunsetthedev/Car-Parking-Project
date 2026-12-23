// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public class ParkingFloorService : IParkingFloorService
{
    private readonly SmartParkBusinessDbContext _context;

    public ParkingFloorService(
        SmartParkBusinessDbContext context)
    {
        _context = context;
    }

    // 1. Index
    public async Task<List<ParkingFloorViewModel>> GetAllAsync()
    {
        return await _context.ParkingFloors
            .Where(floorItem => floorItem.DeletedAt == null)
            .Select(floorItem => new ParkingFloorViewModel
            {
                ParkingFloorId = floorItem.ParkingFloorId,
                FloorName = floorItem.FloorName,
                IsActive = floorItem.IsActive,

                // Total related zones
                TotalZones = _context.ParkingZones
                    .Count(zoneItem =>
                        zoneItem.ParkingFloorId == floorItem.ParkingFloorId &&
                        zoneItem.DeletedAt == null),

                // Total parking spots
                TotalSpots = _context.ParkingSpots
                    .Count(spotItem =>
                        spotItem.ParkingZone.ParkingFloorId == floorItem.ParkingFloorId &&
                        spotItem.ParkingZone.DeletedAt == null &&
                        spotItem.DeletedAt == null),

                // Available parking spots
                AvailableSpots = _context.ParkingSpots
                    .Count(spotItem =>
                        spotItem.ParkingZone.ParkingFloorId == floorItem.ParkingFloorId &&
                        floorItem.IsActive &&
                        spotItem.ParkingZone.IsActive &&
                        spotItem.ParkingZone.DeletedAt == null &&
                        spotItem.DeletedAt == null &&
                        spotItem.SpotStatus == "Available" &&
                        spotItem.IsAvailableForUse)
            })
            .ToListAsync();
    }

    // 2. Get By Id
    public async Task<ParkingFloorViewModel?> GetByIdAsync(int id)
    {
        return await _context.ParkingFloors
            .Where(floorItem =>
                floorItem.ParkingFloorId == id &&
                floorItem.DeletedAt == null)
            .Select(floorItem => new ParkingFloorViewModel
            {
                ParkingFloorId = floorItem.ParkingFloorId,
                FloorName = floorItem.FloorName,
                IsActive = floorItem.IsActive
            })
            .FirstOrDefaultAsync();
    }

    // 3. Create
    public async Task<string?> CreateAsync(
        ParkingFloorViewModel model)
    {

       
        // Note by Thiha: Validate the required name before trimming.
        if (string.IsNullOrWhiteSpace(model.FloorName))
        {
            return "Floor name is required.";
        }

        string floorName = model.FloorName.Trim();

        bool isDuplicate = await _context.ParkingFloors
            .IgnoreQueryFilters()
            .AnyAsync(floorItem => floorItem.FloorName == floorName);

        if (isDuplicate)
        {
            return "Floor name already exists.";
        }

        var floor = new ParkingFloor
        {
            FloorName = floorName,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.ParkingFloors.Add(floor);

        await _context.SaveChangesAsync();

        return null;
    }

    // 4. Update
    public async Task<string?> UpdateAsync(
        ParkingFloorViewModel model)
    {
        var floor = await _context.ParkingFloors
            .FirstOrDefaultAsync(floorItem =>
                floorItem.ParkingFloorId == model.ParkingFloorId &&
                floorItem.DeletedAt == null);

        if (floor == null)
        {
            return "Parking floor not found.";
        }

        // Note by Thiha: Validate the required name before trimming.
        if (string.IsNullOrWhiteSpace(model.FloorName))
        {
            return "Floor name is required.";
        }

        string floorName = model.FloorName.Trim();

        bool isDuplicate = await _context.ParkingFloors
            .IgnoreQueryFilters()
            .AnyAsync(floorItem =>
                floorItem.FloorName == floorName &&
                floorItem.ParkingFloorId != model.ParkingFloorId);

        if (isDuplicate)
        {
            return "Floor name already exists.";
        }

        // Update floor information only
        floor.FloorName = floorName;
        floor.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 5. Change Status ( index  )
    public async Task<string?> ChangeStatusAsync(int id)
    {
        var floor = await _context.ParkingFloors
            .FirstOrDefaultAsync(floorItem =>
                floorItem.ParkingFloorId == id &&
                floorItem.DeletedAt == null);

        if (floor == null)
        {
            return "Parking floor not found.";
        }

        // Validate before deactivation
        if (floor.IsActive)
        {
            bool hasParkedCars =
                await HasParkedCarsAsync(id);

            if (hasParkedCars)
            {
                return "Cannot deactivate a floor with parked cars.";
            }

            bool hasActiveZones = await _context.ParkingZones
                .AnyAsync(zoneItem =>
                    zoneItem.ParkingFloorId == id &&
                    zoneItem.IsActive &&
                    zoneItem.DeletedAt == null);

            if (hasActiveZones)
            {
                return "Cannot deactivate a floor with active zones.";
            }

            bool hasAvailableSpots = await _context.ParkingSpots
                .AnyAsync(spotItem =>
                    spotItem.ParkingZone.ParkingFloorId == id &&
                    spotItem.ParkingZone.DeletedAt == null &&
                    spotItem.DeletedAt == null &&
                    spotItem.IsAvailableForUse);

            if (hasAvailableSpots)
            {
                return "Cannot deactivate a floor with usable parking spots.";
            }
        }

        // Active to Inactive / Inactive to Active
        floor.IsActive = !floor.IsActive;
        floor.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 6. Soft Delete
    public async Task<string?> DeleteAsync(int id)
    {
        var floor = await _context.ParkingFloors
            .FirstOrDefaultAsync(floorItem =>
                floorItem.ParkingFloorId == id &&
                floorItem.DeletedAt == null);

        if (floor == null)
        {
            return "Parking floor not found.";
        }

        bool hasParkedCars =
            await HasParkedCarsAsync(id);

        if (hasParkedCars)
        {
            return "Cannot delete a floor with parked cars.";
        }

        bool hasZones = await _context.ParkingZones
            .AnyAsync(zoneItem =>
                zoneItem.ParkingFloorId == id &&
                zoneItem.DeletedAt == null);

        if (hasZones)
        {
            return "Cannot delete a floor with existing zones.";
        }

        floor.IsActive = false;
        floor.DeletedAt = DateTime.UtcNow;
        floor.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 7. Check parked cars
    private async Task<bool> HasParkedCarsAsync(int floorId)
    {
        var spotIds = _context.ParkingSpots
            .IgnoreQueryFilters()
            .Where(spotItem =>
                spotItem.ParkingZone.ParkingFloorId == floorId)
            .Select(spotItem => spotItem.ParkingSpotId);

        return await _context.ParkingSessions
            .AnyAsync(sessionItem =>
                spotIds.Contains(sessionItem.ParkingSpotId) &&
                sessionItem.SessionStatus == "Active");
    }
}