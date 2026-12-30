using System.ComponentModel.DataAnnotations;

namespace SmartPark.ViewModels;

public class ParkingViewModels
{
}

public class ParkingFloorViewModel
{
    public int ParkingFloorId { get; set; }

    [Required(ErrorMessage = "Floor name is required.")]
    [StringLength(50, ErrorMessage = "Floor name cannot exceed 50 characters.")]
    public string FloorName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    // Total Zones
    public int TotalZones { get; set; }

    // Parking Availability
    public int TotalSpots { get; set; }

    public int AvailableSpots { get; set; }

    public int NotAvailableSpots => TotalSpots - AvailableSpots;
}
public class ParkingZoneViewModel
{
    public int ParkingZoneId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a parking floor.")]
    public int ParkingFloorId { get; set; }

    [Required(ErrorMessage = "Zone name is required.")]
    [StringLength(50, ErrorMessage = "Zone name cannot exceed 50 characters.")]
    public string ZoneName { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Description cannot exceed 200 characters.")]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public string? FloorName { get; set; }

    [Range(1, 26, ErrorMessage = "Create between 1 and 26 zones.")]
    public int ZoneCount { get; set; } = 1;

    [Range(1, 1000, ErrorMessage = "Each zone must have between 1 and 1,000 spots.")]
    public int SpotsPerZone { get; set; } = 20;

    [Range(1, 3, ErrorMessage = "Select a valid spot type.")]
    public int SpotType { get; set; } = 1;

    // Parking Zone Availability
    public int TotalSpots { get; set; }

    public int AvailableSpots { get; set; }

    public int NotAvailableSpots => TotalSpots - AvailableSpots;
}

public sealed class ParkingLayoutViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Select a parking floor.")]
    public int ParkingFloorId { get; set; }

    [Range(1, 26, ErrorMessage = "Create between 1 and 26 zones at a time.")]
    public int ZoneCount { get; set; } = 4;

    [Range(1, 1000, ErrorMessage = "Each zone must have between 1 and 1,000 spots.")]
    public int SpotsPerZone { get; set; } = 50;

    [Range(1, 3, ErrorMessage = "Select a valid spot type.")]
    public int SpotType { get; set; } = 1;
}



public class ParkingSpotViewModel
{
    public int ParkingSpotId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a parking zone.")]
    public int ParkingZoneId { get; set; }

    [Required(ErrorMessage = "Spot number is required.")]
    [StringLength(20, ErrorMessage = "Spot number cannot exceed 20 characters.")]
    public string SpotNumber { get; set; } = string.Empty;

    [Range(1, 3,
        ErrorMessage = "Please select a valid spot type.")]
    public int SpotType { get; set; } = 1;

    public string SpotStatus { get; set; } = "Available";

    public bool IsAvailableForUse { get; set; } = true;

    public string? ZoneName { get; set; }

    public string? FloorName { get; set; }

    public bool IsZoneActive { get; set; }

    public bool IsFloorActive { get; set; }

    public string SpotTypeName => SpotType switch
    {
        1 => "Walk-in",
        2 => "VIP",
        3 => "Owned",
        _ => "Unknown"
    };

    public bool IsActuallyAvailable =>
        SpotStatus == "Available" &&
        IsAvailableForUse &&
        IsZoneActive &&
        IsFloorActive;

    public string DisplayStatus
    {
        get
        {
            if (SpotStatus != "Available")
            {
                return SpotStatus;
            }

            if (!IsAvailableForUse ||
                !IsZoneActive ||
                !IsFloorActive)
            {
                return "Disabled";
            }

            return "Available";
        }
    }
}


public class ParkingRateViewModel
{
    public int ParkingRateId { get; set; }

    [Range(typeof(decimal), "0", "9999999999999999.99",
        ErrorMessage = "Please enter a valid hourly rate.")]
    public decimal HourlyRate { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Billing unit must be greater than zero.")]
    public int BillingUnitMinutes { get; set; } = 60;

    [Range(typeof(decimal), "0", "9999999999999999.99",
        ErrorMessage = "Please enter a valid lost ticket fee.")]
    public decimal LostTicketFee { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsUsed { get; set; }
}