namespace Car_Parking_Project.ViewModels;

public class SpotTransferHistoryViewModel
{
    public string PreviousSpotNumber { get; set; } = string.Empty;
    public string NewSpotNumber { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
    public string? Reason { get; set; }
}
