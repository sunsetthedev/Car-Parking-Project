using Microsoft.AspNetCore.Identity;

namespace Car_Parking_Project.Models;

/// <summary>Identity user mapped to dbo.Users in the supplied SmartParkDB schema.</summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

/// <summary>Identity role mapped to dbo.Roles in the supplied SmartParkDB schema.</summary>
public class ApplicationRole : IdentityRole
{
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}
