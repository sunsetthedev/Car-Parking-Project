namespace Car_Parking_Project.ViewModels;

public sealed class ParkingSpotAvailabilityViewModel
{
    public int ParkingSpotId { get; set; }
    public string SpotNumber { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public string FloorName { get; set; } = string.Empty;
    public string SpotStatus { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
}
