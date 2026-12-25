using System.ComponentModel.DataAnnotations;

namespace SmartPark.Models.Business;

public class ParkingZone
{
    public int ParkingZoneId { get; set; }

    public int ParkingFloorId { get; set; }

    [Required]
    [StringLength(50)]
    public string ZoneName { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    // Navigation Properties
    public ParkingFloor ParkingFloor { get; set; } = null!;

    public ICollection<ParkingSpot> ParkingSpots { get; set; }
        = new List<ParkingSpot>();
}