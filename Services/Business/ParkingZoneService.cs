// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public class ParkingZoneService : IParkingZoneService
{
    private readonly SmartParkBusinessDbContext _context;

    public ParkingZoneService(
        SmartParkBusinessDbContext context)
    {
        _context = context;
    }

    // 1. Index
    public async Task<List<ParkingZoneViewModel>> GetAllAsync()
    {
        return await _context.ParkingZones
            .Where(zoneItem =>
                zoneItem.DeletedAt == null &&
                zoneItem.ParkingFloor.DeletedAt == null)
            .Select(zoneItem => new ParkingZoneViewModel
            {
                ParkingZoneId = zoneItem.ParkingZoneId,
                ParkingFloorId = zoneItem.ParkingFloorId,
                ZoneName = zoneItem.ZoneName,
                Description = zoneItem.Description,
                IsActive = zoneItem.IsActive,
                FloorName = zoneItem.ParkingFloor.FloorName,

                // Total parking spots
                TotalSpots = _context.ParkingSpots
                    .Count(spotItem =>
                        spotItem.ParkingZoneId == zoneItem.ParkingZoneId &&
                        spotItem.DeletedAt == null),

                // Available parking spots
                AvailableSpots = _context.ParkingSpots
                    .Count(spotItem =>
                        spotItem.ParkingZoneId == zoneItem.ParkingZoneId &&
                        zoneItem.IsActive &&
                        zoneItem.ParkingFloor.IsActive &&
                        spotItem.DeletedAt == null &&
                        spotItem.SpotStatus == "Available" &&
                        spotItem.IsAvailableForUse)
            })
            .ToListAsync();
    }

    // 2. Get By Id
    public async Task<ParkingZoneViewModel?> GetByIdAsync(int id)
    {
        return await _context.ParkingZones
            .Where(zoneItem =>
                zoneItem.ParkingZoneId == id &&
                zoneItem.DeletedAt == null)
            .Select(zoneItem => new ParkingZoneViewModel
            {
                ParkingZoneId = zoneItem.ParkingZoneId,
                ParkingFloorId = zoneItem.ParkingFloorId,
                ZoneName = zoneItem.ZoneName,
                Description = zoneItem.Description,
                IsActive = zoneItem.IsActive,
                FloorName = zoneItem.ParkingFloor.FloorName
            })
            .FirstOrDefaultAsync();
    }

    // 3. Parking Floor Dropdown
    public async Task<List<SelectListItem>> GetFloorsAsync(
        int? currentFloorId = null)
    {
        return await _context.ParkingFloors
            .Where(floorItem =>
                floorItem.DeletedAt == null &&
                (floorItem.IsActive ||
                 floorItem.ParkingFloorId == currentFloorId))
            .Select(floorItem => new SelectListItem
            {
                Value = floorItem.ParkingFloorId.ToString(),
                Text = floorItem.FloorName
            })
            .ToListAsync();
    }

    // 4. Create
    public async Task<string?> CreateAsync(
        ParkingZoneViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.ZoneName))
        {
            return "Zone name is required.";
        }

        string zoneName = model.ZoneName.Trim();

        // Check active parking floor
        bool floorExists = await _context.ParkingFloors
            .AnyAsync(floorItem =>
                floorItem.ParkingFloorId == model.ParkingFloorId &&
                floorItem.IsActive &&
                floorItem.DeletedAt == null);

        if (!floorExists)
        {
            return "Please select an active parking floor.";
        }

        // Check duplicate zone name
        bool isDuplicate = await _context.ParkingZones
            .IgnoreQueryFilters()
            .AnyAsync(zoneItem =>
                zoneItem.ParkingFloorId == model.ParkingFloorId &&
                zoneItem.ZoneName == zoneName);

        if (isDuplicate)
        {
            return "Zone name already exists on this floor.";
        }

        // Create parking zone
        var zone = new ParkingZone
        {
            ParkingFloorId = model.ParkingFloorId,
            ZoneName = zoneName,
            Description = null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.ParkingZones.Add(zone);

        await _context.SaveChangesAsync();

        return null;
    }

    // 5. Update
    public async Task<string?> UpdateAsync(
        ParkingZoneViewModel model)
    {
        var zone = await _context.ParkingZones
            .FirstOrDefaultAsync(zoneItem =>
                zoneItem.ParkingZoneId == model.ParkingZoneId &&
                zoneItem.DeletedAt == null);

        if (zone == null)
        {
            return "Parking zone not found.";
        }

        if (string.IsNullOrWhiteSpace(model.ZoneName))
        {
            return "Zone name is required.";
        }

        string zoneName = model.ZoneName.Trim();

        // Check selected parking floor
        var floor = await _context.ParkingFloors
            .FirstOrDefaultAsync(floorItem =>
                floorItem.ParkingFloorId == model.ParkingFloorId &&
                floorItem.DeletedAt == null);

        if (floor == null)
        {
            return "Parking floor not found.";
        }

        // Prevent moving to an inactive floor
        if (!floor.IsActive &&
            zone.ParkingFloorId != model.ParkingFloorId)
        {
            return "Please select an active parking floor.";
        }

        // Check duplicate zone name
        bool isDuplicate = await _context.ParkingZones
            .IgnoreQueryFilters()
            .AnyAsync(zoneItem =>
                zoneItem.ParkingFloorId == model.ParkingFloorId &&
                zoneItem.ZoneName == zoneName &&
                zoneItem.ParkingZoneId != model.ParkingZoneId);

        if (isDuplicate)
        {
            return "Zone name already exists on this floor.";
        }

        // Check existing parking spots
        bool hasSpots = await _context.ParkingSpots
            .IgnoreQueryFilters()
            .AnyAsync(spotItem =>
                spotItem.ParkingZoneId == zone.ParkingZoneId);

        // Prevent changing floor when spots exist
        if (hasSpots &&
            zone.ParkingFloorId != model.ParkingFloorId)
        {
            return "Cannot change the floor of a zone with parking spots.";
        }

        // Update parking zone
        zone.ParkingFloorId = model.ParkingFloorId;
        zone.ZoneName = zoneName;
        zone.UpdatedAt = DateTime.UtcNow;

        // Existing Description and IsActive remain unchanged.

        await _context.SaveChangesAsync();

        return null;
    }

    // 6. Change Status
    public async Task<string?> ChangeStatusAsync(int id)
    {
        var zone = await _context.ParkingZones
            .FirstOrDefaultAsync(zoneItem =>
                zoneItem.ParkingZoneId == id &&
                zoneItem.DeletedAt == null);

        if (zone == null)
        {
            return "Parking zone not found.";
        }

        if (zone.IsActive)
        {
            // Prevent deactivation when cars are parked
            bool hasParkedCars =
                await HasParkedCarsAsync(id);

            if (hasParkedCars)
            {
                return "Cannot deactivate a zone with parked cars.";
            }
        }
        else
        {
            // Parent floor must be active
            bool floorIsActive = await _context.ParkingFloors
                .AnyAsync(floorItem =>
                    floorItem.ParkingFloorId == zone.ParkingFloorId &&
                    floorItem.IsActive &&
                    floorItem.DeletedAt == null);

            if (!floorIsActive)
            {
                return "Cannot activate a zone under an inactive parking floor.";
            }
        }

        zone.IsActive = !zone.IsActive;
        zone.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 7. Soft Delete
    public async Task<string?> DeleteAsync(int id)
    {
        var zone = await _context.ParkingZones
            .FirstOrDefaultAsync(zoneItem =>
                zoneItem.ParkingZoneId == id &&
                zoneItem.DeletedAt == null);

        if (zone == null)
        {
            return "Parking zone not found.";
        }

        // Check parked cars
        bool hasParkedCars =
            await HasParkedCarsAsync(id);

        if (hasParkedCars)
        {
            return "Cannot delete a zone with parked cars.";
        }

        // Check existing parking spots
        bool hasSpots = await _context.ParkingSpots
            .AnyAsync(spotItem =>
                spotItem.ParkingZoneId == id &&
                spotItem.DeletedAt == null);

        if (hasSpots)
        {
            return "Cannot delete a zone with parking spots.";
        }

        // Soft delete
        zone.IsActive = false;
        zone.DeletedAt = DateTime.UtcNow;
        zone.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 8. Check parked cars in this zone
    private async Task<bool> HasParkedCarsAsync(int zoneId)
    {
        var spotIds = _context.ParkingSpots
            .IgnoreQueryFilters()
            .Where(spotItem =>
                spotItem.ParkingZoneId == zoneId)
            .Select(spotItem => spotItem.ParkingSpotId);

        return await _context.ParkingSessions
            .AnyAsync(sessionItem =>
                spotIds.Contains(sessionItem.ParkingSpotId) &&
                sessionItem.SessionStatus == "Active");
    }
}