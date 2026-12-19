using Microsoft.AspNetCore.Mvc.Rendering;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public interface IMembershipService
{
    // ========================================
    // Membership Plan Management - Lesson 6
    // ========================================

    // 1. Index
    Task<List<MembershipPlanViewModel>> GetAllPlansAsync();

    // 2. Get Plan By Id
    Task<MembershipPlanViewModel?> GetPlanByIdAsync(int id);

    // 3. Create Plan
    Task<string?> CreatePlanAsync(MembershipPlanViewModel model);

    // 4. Update Plan
    Task<string?> UpdatePlanAsync(MembershipPlanViewModel model);

    // 5. Soft Delete Plan
    Task<string?> DeletePlanAsync(int id);

    // ========================================
    // Membership Management - Lesson 7
    // ========================================

    // 6. Membership Index
    Task<List<MembershipViewModel>> GetAllMembershipsAsync();

    // 7. Vehicle Dropdown
    Task<IEnumerable<SelectListItem>> GetPurchaseVehiclesAsync();

    // 8. Membership Plan Dropdown
    Task<IEnumerable<SelectListItem>> GetPurchasePlansAsync();

    // 9. Create Membership
    Task<string?> CreateMembershipAsync(
        MembershipPurchaseViewModel model,
        string userId);

    // 10. Active Membership Validation
    Task<bool> HasActiveMembershipAsync(int vehicleId);

    // 11. Owned Parking Spot Dropdown
    Task<IEnumerable<SelectListItem>> GetAvailableOwnedSpotsAsync();

    // 12. Reserved Parking Spot List
    Task<List<ReservedSpotViewModel>> GetReservedSpotsAsync();

    // 13. Membership Details
    Task<MembershipViewModel?> GetMembershipByIdAsync(int id);

    // 14. Membership Renewal
    Task<string?> RenewMembershipAsync(int id, string userId);

    // 15. Membership Cancellation
    Task<string?> CancelMembershipAsync(
        int id,
        string reason,
        string userId);

    // 16. Membership History
    Task<List<MembershipViewModel>> GetMembershipHistoryAsync(
        int vehicleId);

    // 17. Expiring Membership List
    Task<List<MembershipViewModel>> GetExpiringMembershipsAsync();
}