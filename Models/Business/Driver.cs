using System.ComponentModel.DataAnnotations;

namespace SmartPark.Models.Business;

public class Driver
{
    public int DriverId { get; set; }

    [Required, StringLength(100)]
    public string DriverName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? NRCNumber { get; set; }

    [Required, Phone, StringLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(100)]
    public string? Email { get; set; }

    [Required, StringLength(50)]
    public string LicenseNumber { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<VehicleDriver> VehicleDrivers { get; set; } = new List<VehicleDriver>();
}
