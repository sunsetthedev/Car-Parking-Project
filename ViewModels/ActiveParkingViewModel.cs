namespace Car_Parking_Project.ViewModels;

public class ActiveParkingViewModel
{
    public int ParkingSessionId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public string? DriverName { get; set; }
    public string? SpotNumber { get; set; }
    public string ParkingCategory { get; set; } = string.Empty;
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public int ParkedMinutes { get; set; }
    public string SessionStatus { get; set; } = string.Empty;
}
