// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public class ParkingZoneService : IParkingZoneService
{
    // Note by Thiha: Keep existing database status values in one place.
    private const string ActiveStatus = "Active";
    private const string AvailableStatus = "Available";
    private const string PendingStatus = "Pending";
    private const string SuspendedStatus = "Suspended";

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
                        spotItem.SpotStatus == AvailableStatus &&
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

        // Note by Thiha: Validate the database length limit in the service too.
        if (zoneName.Length > 50)
        {
            return "Zone name cannot exceed 50 characters.";
        }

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

        if (model.ZoneCount < 1 || model.ZoneCount > 26)
            return "Create between 1 and 26 zones.";
        if (model.SpotsPerZone < 1 || model.SpotsPerZone > 1000)
            return "Each zone must have between 1 and 1,000 spots.";
        if ((long)model.ZoneCount * model.SpotsPerZone > 1000)
            return "Create no more than 1000 parking spots at a time.";
        if (model.SpotType < 1 || model.SpotType > 3)
            return "Invalid spot type.";

        var now = DateTime.UtcNow;
        var zones = new List<ParkingZone>(model.ZoneCount);
        for (var zoneIndex = 0; zoneIndex < model.ZoneCount; zoneIndex++)
        {
            var generatedName = model.ZoneCount == 1
                ? zoneName
                : $"{zoneName} {ToLetters(zoneIndex)}";
            if (generatedName.Length > 50)
                return "Zone name is too long for the generated zone names.";
            if (await IsDuplicateNameAsync(generatedName, model.ParkingFloorId))
                return $"Zone name '{generatedName}' already exists on this floor.";

            var zone = new ParkingZone
            {
                ParkingFloorId = model.ParkingFloorId,
                ZoneName = generatedName,
                Description = null,
                IsActive = true,
                CreatedAt = now
            };

            for (var spotIndex = 1; spotIndex <= model.SpotsPerZone; spotIndex++)
            {
                var spotNumber = $"{ToLetters(zoneIndex)}-{spotIndex:D3}";
                zone.ParkingSpots.Add(new ParkingSpot
                {
                    ParkingZone = zone,
                    SpotNumber = spotNumber,
                    SpotType = (byte)model.SpotType,
                    SpotStatus = AvailableStatus,
                    IsAvailableForUse = true,
                    CreatedAt = now
                });
            }
            zones.Add(zone);
        }

        _context.ParkingZones.AddRange(zones);

        return await SaveChangesSafelyAsync();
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

        // Note by Thiha: Validate the database length limit in the service too.
        if (zoneName.Length > 50)
        {
            return "Zone name cannot exceed 50 characters.";
        }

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
        bool isDuplicate = await IsDuplicateNameAsync(zoneName, model.ParkingFloorId, model.ParkingZoneId);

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

        return await SaveChangesSafelyAsync();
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

        return await SaveChangesSafelyAsync();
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

        var ownedSpotIds = await _context.ParkingSpots
            .IgnoreQueryFilters()
            .Where(spotItem =>
                spotItem.ParkingZoneId == id &&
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
            return "Cannot delete a zone with an active, pending, or suspended owned parking slot assignment.";
        }

        var now = DateTime.UtcNow;
        var spots = await _context.ParkingSpots
            .IgnoreQueryFilters()
            .Where(spotItem =>
                spotItem.ParkingZoneId == id &&
                spotItem.DeletedAt == null)
            .ToListAsync();
        foreach (var spot in spots)
        {
            spot.IsAvailableForUse = false;
            spot.DeletedAt = now;
            spot.UpdatedAt = now;
        }

        zone.IsActive = false;
        zone.DeletedAt = now;
        zone.UpdatedAt = now;

        return await SaveChangesSafelyAsync();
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
                sessionItem.SessionStatus == ActiveStatus);
    }

    // Note by Thiha: Share duplicate validation between Create and Edit.
    // Deleted names remain reserved because the SQL unique index includes them.
    private async Task<bool> IsDuplicateNameAsync(string zoneName, int floorId, int? excludeId = null)
    {
        return await _context.ParkingZones.IgnoreQueryFilters().AnyAsync(zoneItem =>
            zoneItem.ZoneName == zoneName &&
            zoneItem.ParkingFloorId == floorId &&
            (!excludeId.HasValue || zoneItem.ParkingZoneId != excludeId.Value));
    }

    private static string ToLetters(int value)
    {
        var letters = string.Empty;
        do
        {
            letters = (char)('A' + value % 26) + letters;
            value = value / 26 - 1;
        } while (value >= 0);
        return letters;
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
            return "Unable to save the parking zone. Refresh the page before trying again.";
        }
    }
}