using System.ComponentModel.DataAnnotations;

namespace SmartPark.Models.Business;

public class Vehicle
{
    public int VehicleId { get; set; }
    public int? CustomerId { get; set; }

    [Required, StringLength(20)]
    public string PlateNumber { get; set; } = string.Empty;

    [StringLength(30)]
    public string? VehicleType { get; set; }

    [StringLength(50)]
    public string? Brand { get; set; }

    [StringLength(50)]
    public string? Model { get; set; }

    [StringLength(30)]
    public string? Color { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public Customer? Customer { get; set; }
    public ICollection<VehicleDriver> VehicleDrivers { get; set; } = new List<VehicleDriver>();
    public ICollection<ParkingSession> ParkingSessions { get; set; } = new List<ParkingSession>();
}
