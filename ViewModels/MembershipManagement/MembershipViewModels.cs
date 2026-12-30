

// Lesson 6 - Membership Plan Management
using System.ComponentModel.DataAnnotations;

namespace SmartPark.ViewModels;

public class MembershipPlanViewModel
{
    public int MembershipPlanId { get; set; }

    [Required(ErrorMessage = "Plan name is required.")]
    [StringLength(100)]
    public string PlanName { get; set; } = string.Empty;

    [Range(1, 3)]
    public int MembershipType { get; set; } = 1;

    [Range(1, 12)]
    public int DurationMonths { get; set; } = 1;

    [Range(typeof(decimal), "0.01", "9999999999999999.99",
        ErrorMessage = "Please enter a valid membership fee greater than zero.")]
    public decimal MembershipFee { get; set; }
    [Range(0, int.MaxValue)]
    public int FreeMinutes { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal DiscountPercent { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsUsed { get; set; }

    public string MembershipTypeName => MembershipType switch
    {
        1 => "Normal",
        2 => "VIP",
        3 => "Owned",
        _ => "Unknown"
    };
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
    public int VehicleId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a customer.")]
    public int? ExistingCustomerId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a membership plan.")]
    public int MembershipPlanId { get; set; }

    public int? ReservedParkingSpotId { get; set; }

    public bool CreateNewCustomer { get; set; }

    [StringLength(100)]
    public string? NewCustomerName { get; set; }

    [StringLength(20)]
    [Phone]
    public string? NewCustomerPhoneNumber { get; set; }

    [StringLength(100)]
    [EmailAddress]
    public string? NewCustomerEmail { get; set; }

    [StringLength(300)]
    public string? NewCustomerAddress { get; set; }

    [StringLength(20)]
    public string? NewVehiclePlateNumber { get; set; }

    [StringLength(30)]
    public string? NewVehicleType { get; set; }

    [StringLength(50)]
    public string? NewVehicleBrand { get; set; }

    [StringLength(50)]
    public string? NewVehicleModel { get; set; }

    [StringLength(30)]
    public string? NewVehicleColor { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a payment method.")]
    public int? PaymentMethodId { get; set; }

    public bool ActivateImmediately { get; set; } = true;

    [Required(ErrorMessage = "Choose how to submit the membership request.")]
    [StringLength(20)]
    public string PaymentRequestMethod { get; set; } = "Cashier";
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