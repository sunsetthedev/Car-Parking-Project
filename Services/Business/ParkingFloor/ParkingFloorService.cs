// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public class ParkingFloorService : IParkingFloorService
{
    // Note by Thiha: Keep existing database status values in one place.
    private const string ActiveStatus = "Active";
    private const string AvailableStatus = "Available";
    private const string PendingStatus = "Pending";
    private const string SuspendedStatus = "Suspended";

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
                        spotItem.SpotStatus == AvailableStatus &&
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

        // Note by Thiha: Validate the database length limit in the service too.
        if (floorName.Length > 50)
        {
            return "Floor name cannot exceed 50 characters.";
        }

        bool isDuplicate = await IsDuplicateNameAsync(floorName);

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

        return await SaveChangesSafelyAsync();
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

        // Note by Thiha: Validate the database length limit in the service too.
        if (floorName.Length > 50)
        {
            return "Floor name cannot exceed 50 characters.";
        }

        bool isDuplicate = await IsDuplicateNameAsync(floorName, model.ParkingFloorId);

        if (isDuplicate)
        {
            return "Floor name already exists.";
        }

        // Update floor information only
        floor.FloorName = floorName;
        floor.UpdatedAt = DateTime.UtcNow;

        return await SaveChangesSafelyAsync();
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

        return await SaveChangesSafelyAsync();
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

        var ownedSpotIds = await _context.ParkingSpots
            .IgnoreQueryFilters()
            .Where(spotItem =>
                spotItem.ParkingZone.ParkingFloorId == id &&
                spotItem.DeletedAt == null)
            .Select(spotItem => spotItem.ParkingSpotId)
            .ToListAsync();

        bool hasOwnedAssignment = await _context.ParkingMemberships
            .IgnoreQueryFilters()
            .AnyAsync(membershipItem =>
                membershipItem.ReservedParkingSpotId != null &&
                ownedSpotIds.Contains(membershipItem.ReservedParkingSpotId.Value) &&
                (membershipItem.MembershipStatus == ActiveStatus ||
                 membershipItem.MembershipStatus == PendingStatus ||
                 membershipItem.MembershipStatus == SuspendedStatus));

        if (hasOwnedAssignment)
        {
            return "Cannot delete a floor with an active, pending, or suspended owned parking slot assignment.";
        }

        var now = DateTime.UtcNow;
        var zones = await _context.ParkingZones
            .IgnoreQueryFilters()
            .Where(zoneItem =>
                zoneItem.ParkingFloorId == id &&
                zoneItem.DeletedAt == null)
            .ToListAsync();
        var zoneIds = zones.Select(zone => zone.ParkingZoneId).ToList();
        var spots = await _context.ParkingSpots
            .IgnoreQueryFilters()
            .Where(spotItem =>
                zoneIds.Contains(spotItem.ParkingZoneId) &&
                spotItem.DeletedAt == null)
            .ToListAsync();
        foreach (var spot in spots)
        {
            spot.IsAvailableForUse = false;
            spot.DeletedAt = now;
            spot.UpdatedAt = now;
        }
        foreach (var zone in zones)
        {
            zone.IsActive = false;
            zone.DeletedAt = now;
            zone.UpdatedAt = now;
        }
        floor.IsActive = false;
        floor.DeletedAt = now;
        floor.UpdatedAt = now;

        return await SaveChangesSafelyAsync();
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
                sessionItem.SessionStatus == ActiveStatus);
    }

    // Note by Thiha: Share duplicate validation between Create and Edit.
    // Deleted names remain reserved because the SQL unique index includes them.
    private async Task<bool> IsDuplicateNameAsync(string floorName, int? excludeId = null)
    {
        return await _context.ParkingFloors.IgnoreQueryFilters().AnyAsync(floorItem =>
            floorItem.FloorName == floorName &&
            (!excludeId.HasValue || floorItem.ParkingFloorId != excludeId.Value));
    }

    // Note by Thiha: Return a friendly error when a database write fails.
    // null means success; the controller already handles an error string.
    private async Task<string?> SaveChangesSafelyAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException)
        {
            // Discard failed tracked changes before the controller reloads data.
            _context.ChangeTracker.Clear();
            return "Unable to save the parking floor. Refresh the page before trying again.";
        }
    }
}