using Microsoft.AspNetCore.Mvc.Rendering;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public interface IMembershipService
{
    // Lesson 6

    Task<List<MembershipPlanViewModel>> GetAllPlansAsync();

    Task<MembershipPlanViewModel?> GetPlanByIdAsync(int id);

    Task<string?> CreatePlanAsync(
        MembershipPlanViewModel model);

    Task<string?> UpdatePlanAsync(
        MembershipPlanViewModel model);

    Task<string?> DeletePlanAsync(int id);

    Task<string?> ChangePlanStatusAsync(
        int id, bool isActive);

    // Lesson 7

    Task<List<MembershipViewModel>> GetAllMembershipsAsync();

    Task<IEnumerable<SelectListItem>> GetPurchaseVehiclesAsync();

    Task<IEnumerable<SelectListItem>> GetPurchaseVehiclesAsync(int customerId);

    Task<IEnumerable<SelectListItem>> GetPurchaseCustomersAsync();

    Task<IEnumerable<SelectListItem>> GetCustomerVehiclesAsync(string email);

    Task<List<MembershipViewModel>> GetCustomerMembershipsAsync(string email);

    Task<IEnumerable<SelectListItem>> GetPurchasePlansAsync();

    Task<IEnumerable<SelectListItem>> GetCustomerPlansAsync();

    Task<IEnumerable<SelectListItem>> GetCustomerPaymentMethodsAsync();

    Task<string?> CreateMembershipAsync(
        MembershipPurchaseViewModel model,
        string userId,
        string? customerEmail = null);

    Task<bool> HasActiveMembershipAsync(int vehicleId);

    Task<IEnumerable<SelectListItem>> GetAvailableOwnedSpotsAsync();

    Task<List<ReservedSpotViewModel>> GetReservedSpotsAsync();

    Task<MembershipViewModel?> GetMembershipByIdAsync(int id);

    Task<string?> RenewMembershipAsync(
        int id, string userId);

    Task<string?> CancelMembershipAsync(
        int id, string reason, string userId);

    Task<List<MembershipViewModel>> GetMembershipHistoryAsync(
        int vehicleId);

    Task<List<MembershipViewModel>> GetExpiringMembershipsAsync();
}