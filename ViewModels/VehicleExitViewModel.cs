namespace Car_Parking_Project.ViewModels;

public class VehicleExitViewModel
{
    public int ParkingSessionId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public string? DriverName { get; set; }
    public string? SpotNumber { get; set; }
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public int ParkedMinutes { get; set; }
    public string SessionStatus { get; set; } = string.Empty;
    public bool IsTicketLost { get; set; }
    public DateTime? LostTicketApprovedAt { get; set; }
    public decimal? ParkingFee { get; set; }
    public bool IsPaymentCompleted { get; set; }
    public decimal AppliedHourlyRate { get; set; }
    public int AppliedFreeMinutes { get; set; }
    public decimal AppliedDiscountPercent { get; set; }
    public int BillingUnitMinutes { get; set; }
    public decimal AppliedLostTicketFee { get; set; }
}
