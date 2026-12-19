
/*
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
            .Where(x =>
                x.DeletedAt == null &&
                x.ParkingFloor.DeletedAt == null)
            .Select(x => new ParkingZoneViewModel
            {
                ParkingZoneId = x.ParkingZoneId,
                ParkingFloorId = x.ParkingFloorId,
                ZoneName = x.ZoneName,
                Description = x.Description,
                IsActive = x.IsActive,
                FloorName = x.ParkingFloor.FloorName,

                // Total parking spots
                TotalSpots = _context.ParkingSpots
                    .Count(s =>
                        s.ParkingZoneId == x.ParkingZoneId &&
                        s.DeletedAt == null),

                // Available parking spots
                AvailableSpots = _context.ParkingSpots
                    .Count(s =>
                        s.ParkingZoneId == x.ParkingZoneId &&
                        x.IsActive &&
                        x.ParkingFloor.IsActive &&
                        s.DeletedAt == null &&
                        s.SpotStatus == "Available" &&
                        s.IsAvailableForUse)
            })
            .ToListAsync();
    }

    // 2. Get By Id
    public async Task<ParkingZoneViewModel?> GetByIdAsync(int id)
    {
        return await _context.ParkingZones
            .Where(x =>
                x.ParkingZoneId == id &&
                x.DeletedAt == null)
            .Select(x => new ParkingZoneViewModel
            {
                ParkingZoneId = x.ParkingZoneId,
                ParkingFloorId = x.ParkingFloorId,
                ZoneName = x.ZoneName,
                Description = x.Description,
                IsActive = x.IsActive,
                FloorName = x.ParkingFloor.FloorName
            })
            .FirstOrDefaultAsync();
    }

    // 3. Parking Floor Dropdown
    public async Task<List<SelectListItem>> GetFloorsAsync(
        int? currentFloorId = null)
    {
        return await _context.ParkingFloors
            .Where(x =>
                x.DeletedAt == null &&
                (x.IsActive ||
                 x.ParkingFloorId == currentFloorId))
            .Select(x => new SelectListItem
            {
                Value = x.ParkingFloorId.ToString(),
                Text = x.FloorName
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
            .AnyAsync(x =>
                x.ParkingFloorId == model.ParkingFloorId &&
                x.IsActive &&
                x.DeletedAt == null);

        if (!floorExists)
        {
            return "Please select an active parking floor.";
        }

        // Check duplicate zone name
        bool isDuplicate = await _context.ParkingZones
            .IgnoreQueryFilters()
            .AnyAsync(x =>
                x.ParkingFloorId == model.ParkingFloorId &&
                x.ZoneName == zoneName);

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
            .FirstOrDefaultAsync(x =>
                x.ParkingZoneId == model.ParkingZoneId &&
                x.DeletedAt == null);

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
            .FirstOrDefaultAsync(x =>
                x.ParkingFloorId == model.ParkingFloorId &&
                x.DeletedAt == null);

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
            .AnyAsync(x =>
                x.ParkingFloorId == model.ParkingFloorId &&
                x.ZoneName == zoneName &&
                x.ParkingZoneId != model.ParkingZoneId);

        if (isDuplicate)
        {
            return "Zone name already exists on this floor.";
        }

        // Check existing parking spots
        bool hasSpots = await _context.ParkingSpots
            .IgnoreQueryFilters()
            .AnyAsync(x =>
                x.ParkingZoneId == zone.ParkingZoneId);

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
            .FirstOrDefaultAsync(x =>
                x.ParkingZoneId == id &&
                x.DeletedAt == null);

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
                .AnyAsync(x =>
                    x.ParkingFloorId == zone.ParkingFloorId &&
                    x.IsActive &&
                    x.DeletedAt == null);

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
            .FirstOrDefaultAsync(x =>
                x.ParkingZoneId == id &&
                x.DeletedAt == null);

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
            .AnyAsync(x =>
                x.ParkingZoneId == id &&
                x.DeletedAt == null);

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
            .Where(x =>
                x.ParkingZoneId == zoneId)
            .Select(x => x.ParkingSpotId);

        return await _context.ParkingSessions
            .AnyAsync(x =>
                spotIds.Contains(x.ParkingSpotId) &&
                x.SessionStatus == "Active");
    }
}

*/