namespace Car_Parking_Project.Models;

public class ParkingSpotHistory
{
    public int ParkingSpotHistoryId { get; set; }
    public int ParkingSessionId { get; set; }
    public int PreviousSpotId { get; set; }
    public int NewSpotId { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Reason { get; set; }

    public ParkingSession? ParkingSession { get; set; }
}
