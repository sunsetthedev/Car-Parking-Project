// Note by Thiha: Descriptive lambda parameter names for readability.

using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public class ParkingSlotService : IParkingSpotService
{
    private readonly SmartParkBusinessDbContext _context;

    public ParkingSlotService(
        SmartParkBusinessDbContext context)
    {
        _context = context;
    }

    // 1. Index
    public async Task<List<ParkingSpotViewModel>> GetAllAsync()
    {
        return await _context.ParkingSpots
            .Where(spotItem =>
                spotItem.DeletedAt == null &&
                spotItem.ParkingZone.DeletedAt == null &&
                spotItem.ParkingZone.ParkingFloor.DeletedAt == null)
            .OrderBy(spotItem => spotItem.ParkingZone.ParkingFloor.FloorName)
            .ThenBy(spotItem => spotItem.ParkingZone.ZoneName)
            .ThenBy(spotItem => spotItem.SpotNumber)
            .Select(spotItem => new ParkingSpotViewModel
            {
                ParkingSpotId = spotItem.ParkingSpotId,
                ParkingZoneId = spotItem.ParkingZoneId,
                SpotNumber = spotItem.SpotNumber,
                SpotType = spotItem.SpotType,
                SpotStatus = spotItem.SpotStatus,
                IsAvailableForUse = spotItem.IsAvailableForUse,
                ZoneName = spotItem.ParkingZone.ZoneName,
                FloorName = spotItem.ParkingZone.ParkingFloor.FloorName,
                IsZoneActive = spotItem.ParkingZone.IsActive,
                IsFloorActive = spotItem.ParkingZone.ParkingFloor.IsActive
            })
            .ToListAsync();
    }

    // 2. Get By Id
    public async Task<ParkingSpotViewModel?> GetByIdAsync(int id)
    {
        return await _context.ParkingSpots
            .Where(spotItem =>
                spotItem.ParkingSpotId == id &&
                spotItem.DeletedAt == null &&
                spotItem.ParkingZone.DeletedAt == null &&
                spotItem.ParkingZone.ParkingFloor.DeletedAt == null)
            .Select(spotItem => new ParkingSpotViewModel
            {
                ParkingSpotId = spotItem.ParkingSpotId,
                ParkingZoneId = spotItem.ParkingZoneId,
                SpotNumber = spotItem.SpotNumber,
                SpotType = spotItem.SpotType,
                SpotStatus = spotItem.SpotStatus,
                IsAvailableForUse = spotItem.IsAvailableForUse,
                ZoneName = spotItem.ParkingZone.ZoneName,
                FloorName = spotItem.ParkingZone.ParkingFloor.FloorName,
                IsZoneActive = spotItem.ParkingZone.IsActive,
                IsFloorActive = spotItem.ParkingZone.ParkingFloor.IsActive
            })
            .FirstOrDefaultAsync();
    }

    // 3. Parking Zone Dropdown
    public async Task<List<SelectListItem>> GetZonesAsync(
        int? currentZoneId = null)
    {
        return await _context.ParkingZones
            .Where(zoneItem =>
                zoneItem.DeletedAt == null &&
                zoneItem.ParkingFloor.DeletedAt == null &&
                (
                    (zoneItem.IsActive && zoneItem.ParkingFloor.IsActive) ||
                    zoneItem.ParkingZoneId == currentZoneId
                ))
            .OrderBy(zoneItem => zoneItem.ParkingFloor.FloorName)
            .ThenBy(zoneItem => zoneItem.ZoneName)
            .Select(zoneItem => new SelectListItem
            {
                Value = zoneItem.ParkingZoneId.ToString(),

                Text = zoneItem.ParkingFloor.FloorName + " - " +
                       zoneItem.ZoneName +
                       (!zoneItem.IsActive || !zoneItem.ParkingFloor.IsActive
                           ? " (Inactive)"
                           : "")
            })
            .ToListAsync();
    }

    // 4. Create
    public async Task<string?> CreateAsync(
        ParkingSpotViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.SpotNumber))
        {
            return "Spot number is required.";
        }

        string spotNumber = model.SpotNumber.Trim();

        if (spotNumber.Length > 20)
        {
            return "Spot number cannot exceed 20 characters.";
        }

        // 1 = Walk-in, 2 = VIP, 3 = Owned
        if (model.SpotType < 1 || model.SpotType > 3)
        {
            return "Invalid spot type.";
        }

        bool zoneExists = await IsZoneValidAsync(
            model.ParkingZoneId);

        if (!zoneExists)
        {
            return "Please select an active parking zone.";
        }

        // Check duplicate spot number
        bool isDuplicate = await _context.ParkingSpots
            .IgnoreQueryFilters()
            .AnyAsync(spotItem =>
                spotItem.ParkingZoneId == model.ParkingZoneId &&
                spotItem.SpotNumber == spotNumber);

        if (isDuplicate)
        {
            return "Spot number already exists in this zone.";
        }

        // A zone must contain the same spot type
        bool hasDifferentSpotType = await _context.ParkingSpots
            .AnyAsync(spotItem =>
                spotItem.ParkingZoneId == model.ParkingZoneId &&
                spotItem.DeletedAt == null &&
                spotItem.SpotType != model.SpotType);

        if (hasDifferentSpotType)
        {
            return "All parking spots in this zone must have the same spot type.";
        }

        var spot = new ParkingSpot
        {
            ParkingZoneId = model.ParkingZoneId,
            SpotNumber = spotNumber,
            SpotType = (byte)model.SpotType,
            SpotStatus = "Available",
            IsAvailableForUse = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.ParkingSpots.Add(spot);

        await _context.SaveChangesAsync();

        return null;
    }

    // 5. Update
    public async Task<string?> UpdateAsync(
        ParkingSpotViewModel model)
    {
        var spot = await _context.ParkingSpots
            .FirstOrDefaultAsync(spotItem =>
                spotItem.ParkingSpotId == model.ParkingSpotId &&
                spotItem.DeletedAt == null);

        if (spot == null)
        {
            return "Parking spot not found.";
        }

        if (string.IsNullOrWhiteSpace(model.SpotNumber))
        {
            return "Spot number is required.";
        }

        string spotNumber = model.SpotNumber.Trim();

        if (spotNumber.Length > 20)
        {
            return "Spot number cannot exceed 20 characters.";
        }

        if (model.SpotType < 1 || model.SpotType > 3)
        {
            return "Invalid spot type.";
        }

        bool zoneExists = await _context.ParkingZones
            .AnyAsync(zoneItem =>
                zoneItem.ParkingZoneId == model.ParkingZoneId &&
                zoneItem.DeletedAt == null &&
                zoneItem.ParkingFloor.DeletedAt == null);

        if (!zoneExists)
        {
            return "Parking zone not found.";
        }

        bool isZoneChanged =
            spot.ParkingZoneId != model.ParkingZoneId;

        bool isTypeChanged =
            spot.SpotType != model.SpotType;

        bool isZoneActive = await IsZoneValidAsync(
            model.ParkingZoneId);

        if (isZoneChanged && !isZoneActive)
        {
            return "Cannot move a spot to an inactive parking zone.";
        }

        // Check duplicate spot number
        bool isDuplicate = await _context.ParkingSpots
            .IgnoreQueryFilters()
            .AnyAsync(spotItem =>
                spotItem.ParkingZoneId == model.ParkingZoneId &&
                spotItem.SpotNumber == spotNumber &&
                spotItem.ParkingSpotId != model.ParkingSpotId);

        if (isDuplicate)
        {
            return "Spot number already exists in this zone.";
        }

        // Check zone type when moving or changing type
        if (isZoneChanged || isTypeChanged)
        {
            bool hasDifferentSpotType =
                await _context.ParkingSpots
                    .AnyAsync(spotItem =>
                        spotItem.ParkingZoneId == model.ParkingZoneId &&
                        spotItem.ParkingSpotId != model.ParkingSpotId &&
                        spotItem.DeletedAt == null &&
                        spotItem.SpotType != model.SpotType);

            if (hasDifferentSpotType)
            {
                return "All parking spots in this zone must have the same spot type.";
            }
        }

        bool hasChanges =
            isZoneChanged ||
            isTypeChanged ||
            spot.SpotNumber != spotNumber;

        if (hasChanges)
        {
            bool isInUse = await IsSpotInUseAsync(spot);

            if (isInUse)
            {
                return "Cannot modify a spot currently in use.";
            }

            if (spot.SpotStatus == "Maintenance")
            {
                return "Please end maintenance before editing.";
            }
        }

        spot.ParkingZoneId = model.ParkingZoneId;
        spot.SpotNumber = spotNumber;
        spot.SpotType = (byte)model.SpotType;

        // Availability is managed separately from Edit
        spot.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 6. Soft Delete
    public async Task<string?> DeleteAsync(int id)
    {
        var spot = await _context.ParkingSpots
            .FirstOrDefaultAsync(spotItem =>
                spotItem.ParkingSpotId == id &&
                spotItem.DeletedAt == null);

        if (spot == null)
        {
            return "Parking spot not found.";
        }

        bool isInUse = await IsSpotInUseAsync(spot);

        if (isInUse)
        {
            return "Cannot delete a spot currently in use.";
        }

        spot.IsAvailableForUse = false;
        spot.DeletedAt = DateTime.UtcNow;
        spot.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 7. Enable / Disable
    public async Task<string?> ChangeAvailabilityAsync(int id)
    {
        var spot = await _context.ParkingSpots
            .FirstOrDefaultAsync(spotItem =>
                spotItem.ParkingSpotId == id &&
                spotItem.DeletedAt == null);

        if (spot == null)
        {
            return "Parking spot not found.";
        }

        if (spot.SpotStatus != "Available")
        {
            return "Only spots with Available status can be enabled or disabled.";
        }

        bool isInUse = await IsSpotInUseAsync(spot);

        if (isInUse)
        {
            return "Cannot change a spot currently in use.";
        }

        // Enabling requires an active zone and floor
        if (!spot.IsAvailableForUse)
        {
            bool isZoneActive = await IsZoneValidAsync(
                spot.ParkingZoneId);

            if (!isZoneActive)
            {
                return "Cannot enable a spot in an inactive floor or zone.";
            }
        }

        spot.IsAvailableForUse = !spot.IsAvailableForUse;
        spot.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 8. Maintenance Management
    public async Task<string?> SetMaintenanceAsync(
        int id, bool isMaintenance)
    {
        var spot = await _context.ParkingSpots
            .FirstOrDefaultAsync(spotItem =>
                spotItem.ParkingSpotId == id &&
                spotItem.DeletedAt == null);

        if (spot == null)
        {
            return "Parking spot not found.";
        }

        bool isInUse = await IsSpotInUseAsync(spot);

        if (isInUse)
        {
            return "Cannot change a spot currently in use.";
        }

        if (isMaintenance)
        {
            if (spot.SpotStatus != "Available" ||
                !spot.IsAvailableForUse)
            {
                return "Only enabled and available spots can enter maintenance.";
            }

            spot.SpotStatus = "Maintenance";
            spot.IsAvailableForUse = false;
        }
        else
        {
            if (spot.SpotStatus != "Maintenance")
            {
                return "This spot is not under maintenance.";
            }

            bool zoneExists = await IsZoneValidAsync(
                spot.ParkingZoneId);

            if (!zoneExists)
            {
                return "The parking floor or zone is inactive.";
            }

            spot.SpotStatus = "Available";
            spot.IsAvailableForUse = true;
        }

        spot.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 9. Check Active Zone and Floor
    private async Task<bool> IsZoneValidAsync(int zoneId)
    {
        return await _context.ParkingZones
            .AnyAsync(zoneItem =>
                zoneItem.ParkingZoneId == zoneId &&
                zoneItem.IsActive &&
                zoneItem.DeletedAt == null &&
                zoneItem.ParkingFloor.IsActive &&
                zoneItem.ParkingFloor.DeletedAt == null);
    }

    // 10. Check Whether Spot Is In Use
    private async Task<bool> IsSpotInUseAsync(ParkingSpot spot)
    {
        if (spot.SpotStatus == "Occupied" ||
            spot.SpotStatus == "Reserved")
        {
            return true;
        }

        bool hasParkedCar = await _context.ParkingSessions
            .AnyAsync(sessionItem =>
                sessionItem.ParkingSpotId == spot.ParkingSpotId &&
                sessionItem.SessionStatus == "Active");

        bool hasMembership = await _context.ParkingMemberships
            .AnyAsync(membershipItem =>
                membershipItem.ReservedParkingSpotId == spot.ParkingSpotId &&
                (
                    membershipItem.MembershipStatus == "Active" ||
                    membershipItem.MembershipStatus == "Pending" ||
                    membershipItem.MembershipStatus == "Suspended"
                ));

        return hasParkedCar || hasMembership;
    }
}
