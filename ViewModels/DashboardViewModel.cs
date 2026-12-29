namespace SmartPark.ViewModels;

public class DashboardViewModel
{
    public string Role { get; set; } = "Admin";
    public string UserName { get; set; } = string.Empty;
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int TotalNotifications { get; set; }
    public int TotalSecurityLogs { get; set; }
    public int ActiveSessions { get; set; }
    public int AvailableSpots { get; set; }
    public int PendingMemberships { get; set; }
    public int UnpaidParkingSessions { get; set; }
    public int EntriesToday { get; set; }
    public int ExitsToday { get; set; }
    public decimal PaymentsToday { get; set; }
}