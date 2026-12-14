using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Car_Parking_Project.ViewModels;

public class VehicleDriverViewModel
{
    public int DriverId { get; set; }
    [Required] public int VehicleId { get; set; }
    public bool IsPrimary { get; set; }
    public string? DriverName { get; set; }
    public string? PlateNumber { get; set; }
    public IEnumerable<SelectListItem> Vehicles { get; set; } = Enumerable.Empty<SelectListItem>();
}
