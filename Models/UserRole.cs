
using Microsoft.AspNetCore.Identity;

namespace SmartPark.Models;

public class UserRole : IdentityUserRole<string>
{
    public DateTime CreatedAt { get; set; }
}
