using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartPark.Models.Business;

// ERD mapping: dbo.ParkingSpots
[Table("ParkingSpots", Schema = "dbo")]
public class ParkingSlot
{
    [Key]
    public int ParkingSpotId { get; set; }

    public int ParkingZoneId { get; set; }

    [Required]
    [StringLength(20)]
    public string SpotNumber { get; set; } = string.Empty;

    public byte SpotType { get; set; } = 1;

    [Required]
    [StringLength(20)]
    public string SpotStatus { get; set; } = "Available";

    public bool IsAvailableForUse { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    // Navigation Property
    public ParkingZone ParkingZone { get; set; } = null!;
}