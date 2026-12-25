using System.ComponentModel.DataAnnotations;

namespace SmartPark.Models.Business;

public class ParkingSession
{
    public int ParkingSessionId { get; set; }

    [Required, StringLength(50)]
    public string TicketNumber { get; set; } = string.Empty;

    public int VehicleId { get; set; }
    public int? DriverId { get; set; }
    public int ParkingSpotId { get; set; }
    public int? ParkingMembershipId { get; set; }
    public int ParkingRateId { get; set; }

    [Required]
    public string EntryCheckerUserId { get; set; } = string.Empty;

    public string? CashierUserId { get; set; }
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public decimal AppliedHourlyRate { get; set; }
    public int AppliedFreeMinutes { get; set; }
    public decimal AppliedDiscountPercent { get; set; }
    public decimal? ParkingFee { get; set; }
    public bool IsTicketLost { get; set; }
    public decimal AppliedLostTicketFee { get; set; }
    public string? LostTicketApprovedByUserId { get; set; }
    public DateTime? LostTicketApprovedAt { get; set; }

    [Required, StringLength(20)]
    public string SessionStatus { get; set; } = "Active";

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Vehicle? Vehicle { get; set; }
    public Driver? Driver { get; set; }
}
