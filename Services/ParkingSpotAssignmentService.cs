using Car_Parking_Project.Interfaces;
using Car_Parking_Project.ViewModels;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;

namespace Car_Parking_Project.Services;

/// <summary>
/// Assigns spots created by the Parking/Floor module. Walk-in and expired
/// memberships use a zone whose name contains "Walk-in"; active members use
/// standard/VIP/owned spots according to their membership plan.
/// </summary>
public class ParkingSpotAssignmentService : IParkingSpotAssignmentService
{
    private readonly SmartParkBusinessDbContext _db;

    public ParkingSpotAssignmentService(SmartParkBusinessDbContext db) => _db = db;

    public async Task<ParkingSpotOptionViewModel?> AssignAvailableSpotAsync(
        byte membershipType, int? reservedParkingSpotId, bool isWalkIn)
    {
        // Owned membership has one reserved spot. It may be in Reserved state
        // while its member is outside, so it is handled separately.
        if (!isWalkIn && membershipType == 3)
        {
            if (!reservedParkingSpotId.HasValue)
                throw new InvalidOperationException(
                    "This Owned membership has no reserved parking spot. Ask Admin to assign one.");

            var reservedSpot = await _db.Database.SqlQuery<ParkingSpotOptionViewModel>($"""
                SELECT TOP (1) ps.ParkingSpotId, ps.SpotNumber
                FROM dbo.ParkingSpots ps
                INNER JOIN dbo.ParkingZones pz ON pz.ParkingZoneId = ps.ParkingZoneId
                INNER JOIN dbo.ParkingFloors pf ON pf.ParkingFloorId = pz.ParkingFloorId
                WHERE ps.ParkingSpotId = {reservedParkingSpotId.Value}
                  AND ps.SpotType = 3
                  AND ps.IsAvailableForUse = 1
                  AND ps.DeletedAt IS NULL
                  AND pz.IsActive = 1 AND pz.DeletedAt IS NULL
                  AND pf.IsActive = 1 AND pf.DeletedAt IS NULL
                  AND ps.SpotStatus IN (N'Available', N'Reserved')
                """).FirstOrDefaultAsync();

            if (reservedSpot == null) return null;

            var changed = await _db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.ParkingSpots
                SET SpotStatus = N'Occupied', UpdatedAt = SYSUTCDATETIME()
                WHERE ParkingSpotId = {reservedSpot.ParkingSpotId}
                  AND SpotType = 3 AND IsAvailableForUse = 1 AND DeletedAt IS NULL
                  AND SpotStatus IN (N'Available', N'Reserved')
                """);

            return changed == 1 ? reservedSpot : null;
        }

        // Under the caller's serializable transaction, retrieve eligible spots
        // and atomically occupy the first spot that is still free.
        var candidates = await GetAvailableSpotsAsync(membershipType, reservedParkingSpotId, isWalkIn);
        foreach (var candidate in candidates)
        {
            if (await OccupySpecificSpotAsync(candidate.ParkingSpotId))
                return candidate;
        }

        return null;
    }

    public async Task<IReadOnlyList<ParkingSpotOptionViewModel>> GetAvailableSpotsAsync(
        byte membershipType, int? reservedParkingSpotId, bool isWalkIn)
    {
        if (isWalkIn)
        {
            return await _db.Database.SqlQuery<ParkingSpotOptionViewModel>($"""
                SELECT ps.ParkingSpotId, ps.SpotNumber
                FROM dbo.ParkingSpots ps
                INNER JOIN dbo.ParkingZones pz ON pz.ParkingZoneId = ps.ParkingZoneId
                INNER JOIN dbo.ParkingFloors pf ON pf.ParkingFloorId = pz.ParkingFloorId
                WHERE ps.SpotType = 1
                  AND ps.IsAvailableForUse = 1 AND ps.DeletedAt IS NULL
                  AND ps.SpotStatus = N'Available'
                  AND pz.IsActive = 1 AND pz.DeletedAt IS NULL
                  AND pf.IsActive = 1 AND pf.DeletedAt IS NULL
                  AND (pz.ZoneName LIKE N'%Walk-in%' OR pz.ZoneName LIKE N'%Walkin%' OR pz.ZoneName LIKE N'%Walk In%')
                ORDER BY ps.SpotNumber
                """).ToListAsync();
        }

        if (membershipType == 3)
        {
            return await _db.Database.SqlQuery<ParkingSpotOptionViewModel>($"""
                SELECT ps.ParkingSpotId, ps.SpotNumber
                FROM dbo.ParkingSpots ps
                INNER JOIN dbo.ParkingZones pz ON pz.ParkingZoneId = ps.ParkingZoneId
                INNER JOIN dbo.ParkingFloors pf ON pf.ParkingFloorId = pz.ParkingFloorId
                WHERE ps.SpotType = 3
                  AND ps.IsAvailableForUse = 1 AND ps.DeletedAt IS NULL
                  AND ps.SpotStatus = N'Available'
                  AND pz.IsActive = 1 AND pz.DeletedAt IS NULL
                  AND pf.IsActive = 1 AND pf.DeletedAt IS NULL
                ORDER BY ps.SpotNumber
                """).ToListAsync();
        }

        if (membershipType == 2)
        {
            return await _db.Database.SqlQuery<ParkingSpotOptionViewModel>($"""
                SELECT ps.ParkingSpotId, ps.SpotNumber
                FROM dbo.ParkingSpots ps
                INNER JOIN dbo.ParkingZones pz ON pz.ParkingZoneId = ps.ParkingZoneId
                INNER JOIN dbo.ParkingFloors pf ON pf.ParkingFloorId = pz.ParkingFloorId
                WHERE ps.SpotType IN (1, 2)
                  AND ps.IsAvailableForUse = 1 AND ps.DeletedAt IS NULL
                  AND ps.SpotStatus = N'Available'
                  AND pz.IsActive = 1 AND pz.DeletedAt IS NULL
                  AND pf.IsActive = 1 AND pf.DeletedAt IS NULL
                  AND pz.ZoneName NOT LIKE N'%Walk-in%'
                  AND pz.ZoneName NOT LIKE N'%Walkin%'
                  AND pz.ZoneName NOT LIKE N'%Walk In%'
                ORDER BY CASE WHEN ps.SpotType = 2 THEN 0 ELSE 1 END, ps.SpotNumber
                """).ToListAsync();
        }

        return await _db.Database.SqlQuery<ParkingSpotOptionViewModel>($"""
            SELECT ps.ParkingSpotId, ps.SpotNumber
            FROM dbo.ParkingSpots ps
            INNER JOIN dbo.ParkingZones pz ON pz.ParkingZoneId = ps.ParkingZoneId
            INNER JOIN dbo.ParkingFloors pf ON pf.ParkingFloorId = pz.ParkingFloorId
            WHERE ps.SpotType = 1
              AND ps.IsAvailableForUse = 1 AND ps.DeletedAt IS NULL
              AND ps.SpotStatus = N'Available'
              AND pz.IsActive = 1 AND pz.DeletedAt IS NULL
              AND pf.IsActive = 1 AND pf.DeletedAt IS NULL
              AND pz.ZoneName NOT LIKE N'%Walk-in%'
              AND pz.ZoneName NOT LIKE N'%Walkin%'
              AND pz.ZoneName NOT LIKE N'%Walk In%'
            ORDER BY ps.SpotNumber
            """).ToListAsync();
    }

    public async Task<bool> OccupySpecificSpotAsync(int parkingSpotId)
    {
        var affected = await _db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.ParkingSpots
            SET SpotStatus = N'Occupied', UpdatedAt = SYSUTCDATETIME()
            WHERE ParkingSpotId = {parkingSpotId}
              AND IsAvailableForUse = 1 AND DeletedAt IS NULL
              AND SpotStatus = N'Available'
            """);
        return affected == 1;
    }

    public async Task ReleaseSpotAsync(int parkingSpotId, int? reservedParkingSpotId)
    {
        var newStatus = reservedParkingSpotId == parkingSpotId ? "Reserved" : "Available";
        await _db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.ParkingSpots
            SET SpotStatus = {newStatus}, UpdatedAt = SYSUTCDATETIME()
            WHERE ParkingSpotId = {parkingSpotId} AND SpotStatus = N'Occupied'
            """);
    }
}
