using Microsoft.AspNetCore.Identity;

namespace SmartPark.Models;

public class Role : IdentityRole
{
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }
}
