/*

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
            .Where(x => x.DeletedAt == null)
            .Select(x => new ParkingFloorViewModel
            {
                ParkingFloorId = x.ParkingFloorId,
                FloorName = x.FloorName,
                IsActive = x.IsActive,

                // Total related zones
                TotalZones = _context.ParkingZones
                    .Count(z =>
                        z.ParkingFloorId == x.ParkingFloorId &&
                        z.DeletedAt == null),

                // Total parking spots
                TotalSpots = _context.ParkingSpots
                    .Count(s =>
                        s.ParkingZone.ParkingFloorId == x.ParkingFloorId &&
                        s.ParkingZone.DeletedAt == null &&
                        s.DeletedAt == null),

                // Available parking spots
                AvailableSpots = _context.ParkingSpots
                    .Count(s =>
                        s.ParkingZone.ParkingFloorId == x.ParkingFloorId &&
                        x.IsActive &&
                        s.ParkingZone.IsActive &&
                        s.ParkingZone.DeletedAt == null &&
                        s.DeletedAt == null &&
                        s.SpotStatus == "Available" &&
                        s.IsAvailableForUse)
            })
            .ToListAsync();
    }

    // 2. Get By Id
    public async Task<ParkingFloorViewModel?> GetByIdAsync(int id)
    {
        return await _context.ParkingFloors
            .Where(x =>
                x.ParkingFloorId == id &&
                x.DeletedAt == null)
            .Select(x => new ParkingFloorViewModel
            {
                ParkingFloorId = x.ParkingFloorId,
                FloorName = x.FloorName,
                IsActive = x.IsActive
            })
            .FirstOrDefaultAsync();
    }

    // 3. Create
    public async Task<string?> CreateAsync(
        ParkingFloorViewModel model)
    {
        string floorName = model.FloorName.Trim();

        if (string.IsNullOrWhiteSpace(floorName))
        {
            return "Floor name is required.";
        }

        bool isDuplicate = await _context.ParkingFloors
            .IgnoreQueryFilters()
            .AnyAsync(x => x.FloorName == floorName);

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
            .FirstOrDefaultAsync(x =>
                x.ParkingFloorId == model.ParkingFloorId &&
                x.DeletedAt == null);

        if (floor == null)
        {
            return "Parking floor not found.";
        }

        string floorName = model.FloorName.Trim();

        if (string.IsNullOrWhiteSpace(floorName))
        {
            return "Floor name is required.";
        }

        bool isDuplicate = await _context.ParkingFloors
            .IgnoreQueryFilters()
            .AnyAsync(x =>
                x.FloorName == floorName &&
                x.ParkingFloorId != model.ParkingFloorId);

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

    // 5. Change Status
    public async Task<string?> ChangeStatusAsync(int id)
    {
        var floor = await _context.ParkingFloors
            .FirstOrDefaultAsync(x =>
                x.ParkingFloorId == id &&
                x.DeletedAt == null);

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
                .AnyAsync(x =>
                    x.ParkingFloorId == id &&
                    x.IsActive &&
                    x.DeletedAt == null);

            if (hasActiveZones)
            {
                return "Cannot deactivate a floor with active zones.";
            }

            bool hasAvailableSpots = await _context.ParkingSpots
                .AnyAsync(x =>
                    x.ParkingZone.ParkingFloorId == id &&
                    x.ParkingZone.DeletedAt == null &&
                    x.DeletedAt == null &&
                    x.IsAvailableForUse);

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
            .FirstOrDefaultAsync(x =>
                x.ParkingFloorId == id &&
                x.DeletedAt == null);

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
            .AnyAsync(x =>
                x.ParkingFloorId == id &&
                x.DeletedAt == null);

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
            .Where(x =>
                x.ParkingZone.ParkingFloorId == floorId)
            .Select(x => x.ParkingSpotId);

        return await _context.ParkingSessions
            .AnyAsync(x =>
                spotIds.Contains(x.ParkingSpotId) &&
                x.SessionStatus == "Active");
    }
}

*/