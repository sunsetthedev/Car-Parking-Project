// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;

namespace SmartPark.Services.Business;

public class MembershipExpiryService
{
    private readonly SmartParkBusinessDbContext _context;

    public MembershipExpiryService(
        SmartParkBusinessDbContext context)
    {
        _context = context;
    }

    public async Task<int> ExpireMembershipsAsync()
    {
        DateTime now = DateTime.UtcNow;

        // Find expired memberships
        var memberships = await _context.Set<Membership>()
            .Where(membershipItem =>
                (membershipItem.MembershipStatus == "Active" ||
                 membershipItem.MembershipStatus == "Suspended") &&
                membershipItem.ExpiryDate <= now)
            .ToListAsync();

        // Update membership status
        foreach (var membership in memberships)
        {
            membership.MembershipStatus = "Expired";
            membership.UpdatedAt = now;
        }

        // Save changes
        if (memberships.Count > 0)
        {
            await _context.SaveChangesAsync();
        }

        return memberships.Count;
    }
}
