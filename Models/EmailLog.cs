
using System.ComponentModel.DataAnnotations;

namespace SmartPark.Models;

public class EmailLog
{
    [Key]
    public int EmailLogId { get; set; }

    public int? CustomerId { get; set; }

    public int? ParkingMembershipId { get; set; }

    [Required]
    [StringLength(50)]
    public string EmailType { get; set; } = string.Empty;

    [Required]
    [StringLength(256)]
    public string RecipientEmail { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string EmailStatus { get; set; } = "Pending";

    public DateTime? SentAt { get; set; }

    [StringLength(1000)]
    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
