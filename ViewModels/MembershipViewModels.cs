using System.ComponentModel.DataAnnotations;

namespace SmartPark.ViewModels;

public class MembershipViewModels
{
}

// Lesson 6 - Membership Plan Management
public class MembershipPlanViewModel
{
    public int MembershipPlanId { get; set; }

    [Required(ErrorMessage = "Plan name is required.")]
    [StringLength(100)]
    public string PlanName { get; set; } = string.Empty;

    [Range(1, 3,
        ErrorMessage = "Please select a valid membership type.")]
    public int MembershipType { get; set; } = 1;

    [Range(1, 12,
        ErrorMessage = "Please select a valid duration.")]
    public int DurationMonths { get; set; } = 1;

    [Range(typeof(decimal), "0", "9999999999999999.99",
        ErrorMessage = "Please enter a valid membership fee.")]
    public decimal MembershipFee { get; set; }

    [Range(0, int.MaxValue,
        ErrorMessage = "Free minutes cannot be negative.")]
    public int FreeMinutes { get; set; }

    [Range(typeof(decimal), "0", "100",
        ErrorMessage = "Discount must be between 0 and 100.")]
    public decimal DiscountPercent { get; set; }

    public bool IsActive { get; set; } = true;
}

// Lesson 7 - Membership Index
public class MembershipViewModel
{
    public int ParkingMembershipId { get; set; }

    public int VehicleId { get; set; }

    public int MembershipPlanId { get; set; }

    public int? ReservedParkingSpotId { get; set; }

    public string PlateNumber { get; set; } = string.Empty;

    public string PlanName { get; set; } = string.Empty;

    public int MembershipType { get; set; }

    public decimal AgreedFee { get; set; }

    public int AgreedFreeMinutes { get; set; }

    public decimal AgreedDiscountPercent { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime ExpiryDate { get; set; }

    public string MembershipStatus { get; set; } = string.Empty;
}

// Lesson 7 - Membership Purchase
public class MembershipPurchaseViewModel
{
    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a vehicle.")]
    public int VehicleId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a membership plan.")]
    public int MembershipPlanId { get; set; }

    public int? ReservedParkingSpotId { get; set; }
}

// Lesson 7 - Reserved Parking Spot Management
public class ReservedSpotViewModel
{
    public int ParkingSpotId { get; set; }

    public string SpotNumber { get; set; } = string.Empty;

    public string FloorName { get; set; } = string.Empty;

    public string ZoneName { get; set; } = string.Empty;

    public string SpotStatus { get; set; } = string.Empty;

    public bool IsAvailableForUse { get; set; }

    public int? ParkingMembershipId { get; set; }

    public string? PlateNumber { get; set; }

    public string? MembershipStatus { get; set; }

    public DateTime? ExpiryDate { get; set; }

    public bool IsAssigned => ParkingMembershipId != null;
}