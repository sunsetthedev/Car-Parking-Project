using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.ViewModels;
using System.Data;

namespace SmartPark.Services.Business;

public sealed class ParkingLayoutService(SmartParkBusinessDbContext dbContext)
{
    private const int MaximumGeneratedSpots = 1000;

    public async Task<string?> CreateAsync(
        ParkingLayoutViewModel model,
        CancellationToken cancellationToken = default)
    {
        var requestedSpotCount = (long)model.ZoneCount * model.SpotsPerZone;
        if (requestedSpotCount > MaximumGeneratedSpots)
        {
            return $"Create no more than {MaximumGeneratedSpots} spots at a time.";
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var floor = await dbContext.ParkingFloors
            .FirstOrDefaultAsync(floorItem =>
                floorItem.ParkingFloorId == model.ParkingFloorId &&
                floorItem.IsActive &&
                floorItem.DeletedAt == null,
                cancellationToken);

        if (floor is null)
            return "Select an active parking floor.";

        var reservedNames = await dbContext.ParkingZones
            .IgnoreQueryFilters()
            .Where(zone => zone.ParkingFloorId == model.ParkingFloorId)
            .Select(zone => zone.ZoneName)
            .ToListAsync(cancellationToken);
        var usedNames = new HashSet<string>(reservedNames, StringComparer.OrdinalIgnoreCase);
        var zones = new List<ParkingZone>(model.ZoneCount);
        var sequence = 0;

        while (zones.Count < model.ZoneCount)
        {
            var suffix = ToLetters(sequence++);
            var zoneName = $"Zone {suffix}";
            if (!usedNames.Add(zoneName))
                continue;

            var zone = new ParkingZone
            {
                ParkingFloorId = model.ParkingFloorId,
                ZoneName = zoneName,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            for (var spotNumber = 1; spotNumber <= model.SpotsPerZone; spotNumber++)
            {
                zone.ParkingSpots.Add(new ParkingSpot
                {
                    ParkingZone = zone,
                    SpotNumber = $"{suffix}-{spotNumber:D3}",
                    SpotType = (byte)model.SpotType,
                    SpotStatus = "Available",
                    IsAvailableForUse = true,
                    CreatedAt = DateTime.UtcNow
                });
            }

            zones.Add(zone);
        }

        dbContext.ParkingZones.AddRange(zones);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            dbContext.ChangeTracker.Clear();
            return "The parking layout could not be saved. Refresh the page and check for conflicting zone or spot names.";
        }
    }

    private static string ToLetters(int value)
    {
        var letters = string.Empty;
        do
        {
            letters = (char)('A' + value % 26) + letters;
            value = value / 26 - 1;
        }
        while (value >= 0);

        return letters;
    }
}
