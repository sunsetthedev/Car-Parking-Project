using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Car_Parking_Project.ViewModels;

public class VehicleEntryViewModel
{
    [Required, StringLength(20)]
    [Display(Name = "Vehicle plate number")]
    public string PlateNumber { get; set; } = string.Empty;

    [Display(Name = "Driver (optional for walk-in vehicles)")]
    public int? DriverId { get; set; }

    [Display(Name = "Parking spot (optional)")]
    public int? ParkingSpotId { get; set; }

    public bool VehicleFound { get; set; }
    public bool IsWalkIn { get; set; }
    public string? CustomerName { get; set; }
    public string? VehicleDescription { get; set; }
    public string? MembershipStatus { get; set; }
    public string? MembershipType { get; set; }
    public IEnumerable<SelectListItem> Drivers { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> AvailableSpots { get; set; } = Enumerable.Empty<SelectListItem>();
    public IReadOnlyList<ParkingSpotAvailabilityViewModel> SpotAvailability { get; set; } = [];
}
