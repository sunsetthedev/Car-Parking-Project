using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartPark.Models.Business;

public class MembershipPlan
{
    [Key]
    public int MembershipPlanId { get; set; }

    [Required]
    [StringLength(100)]
    public string PlanName { get; set; } = string.Empty;

    public byte MembershipType { get; set; } = 1;

    public int DurationMonths { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal MembershipFee { get; set; }

    public int FreeMinutes { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal DiscountPercent { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }
}