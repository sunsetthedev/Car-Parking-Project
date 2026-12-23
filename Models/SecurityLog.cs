
using System.ComponentModel.DataAnnotations;

namespace SmartPark.Models;

public class SecurityLog
{
    [Key]
    public int SecurityLogId { get; set; }

    public string? UserId { get; set; }

    [StringLength(100)]
    public string? UserName { get; set; }

    [Required]
    [StringLength(50)]
    public string Action { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
