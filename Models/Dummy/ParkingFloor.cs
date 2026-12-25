using System.ComponentModel.DataAnnotations;

namespace SmartPark.Models.Business;

public class ParkingFloor
{
    public int ParkingFloorId { get; set; }

    [Required]
    [StringLength(50)]
    public string FloorName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    // Navigation Property
    public ICollection<ParkingZone> ParkingZones { get; set; }
        = new List<ParkingZone>();
}