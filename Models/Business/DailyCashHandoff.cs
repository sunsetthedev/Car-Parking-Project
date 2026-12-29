using System.ComponentModel.DataAnnotations;

namespace SmartPark.Models.Business;

public class DailyCashHandoff
{
    public int DailyCashHandoffId { get; set; }
    public DateTime HandoffDate { get; set; }
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal ParkingIncome { get; set; }
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal MembershipIncome { get; set; }
    public decimal TotalIncome { get; set; }
    [Required, StringLength(450)]
    public string SubmittedByUserId { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string SubmittedByName { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    [Required, StringLength(20)]
    public string Status { get; set; } = "Pending";
    public string? ConfirmedByUserId { get; set; }
    public string? ConfirmedByName { get; set; }
    public DateTime? ConfirmedAt { get; set; }
}
