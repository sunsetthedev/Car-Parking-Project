namespace SmartPark.ViewModels;

public class NotificationHistoryViewModel
{
    public int NotificationId { get; set; }

    public string StaffName { get; set; } = string.Empty;

    public string StaffEmail { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }
}