using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartPark.Models.Business;

public class ParkingRate
{
    [Key]
    public int ParkingRateId { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal HourlyRate { get; set; }

    public int BillingUnitMinutes { get; set; } = 60;

    [Column(TypeName = "decimal(18,2)")]
    public decimal LostTicketFee { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }
}