using System.ComponentModel.DataAnnotations;

namespace Car_Parking_Project.ViewModels;

public class DriverViewModel
{
    public int DriverId { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Driver name")]
    public string DriverName { get; set; } = string.Empty;

    [StringLength(50)] public string? NRCNumber { get; set; }
    [Required, Phone, StringLength(20)] public string PhoneNumber { get; set; } = string.Empty;
    [EmailAddress, StringLength(100)] public string? Email { get; set; }
    [Required, StringLength(50)] public string LicenseNumber { get; set; } = string.Empty;
    public List<AssignedVehicleItem> AssignedVehicles { get; set; } = new();
}

public class AssignedVehicleItem
{
    public int VehicleId { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}
