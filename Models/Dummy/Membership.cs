using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartPark.Models.Business;

// ERD mapping: dbo.ParkingMemberships
[Table("ParkingMemberships", Schema = "dbo")]
public class Membership
{
    [Key]
    public int ParkingMembershipId { get; set; }

    public int VehicleId { get; set; }

    public int MembershipPlanId { get; set; }

    public int? ReservedParkingSpotId { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal AgreedFee { get; set; }

    public int AgreedFreeMinutes { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal AgreedDiscountPercent { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime ExpiryDate { get; set; }

    [Required]
    [StringLength(20)]
    public string MembershipStatus { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    [Required]
    [StringLength(450)]
    public string SoldByUserId { get; set; } = string.Empty;

    public DateTime? CancelledAt { get; set; }

    [StringLength(450)]
    public string? CancelledByUserId { get; set; }

    [StringLength(250)]
    public string? CancellationReason { get; set; }
}