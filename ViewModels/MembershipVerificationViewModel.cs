using Microsoft.AspNetCore.Mvc.Rendering;

namespace Car_Parking_Project.ViewModels;

public class MembershipVerificationViewModel
{
    public bool VehicleFound { get; set; }
    public bool IsWalkIn { get; set; }
    public string Status { get; set; } = "Walk-in";
    public string Type { get; set; } = "Walk-in Rate";
    public string? CustomerName { get; set; }
    public string? VehicleDescription { get; set; }
    public IReadOnlyList<SelectListItem> AvailableSpots { get; set; } = [];
    public IReadOnlyList<ParkingSpotAvailabilityViewModel> SpotAvailability { get; set; } = [];
}
