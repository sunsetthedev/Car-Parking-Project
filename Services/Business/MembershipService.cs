/*
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public class MembershipService : IMembershipService
{
    private readonly SmartParkBusinessDbContext _context;

    public MembershipService(
        SmartParkBusinessDbContext context)
    {
        _context = context;
    }

    // ========================================
    // LESSON 6 - MEMBERSHIP PLAN MANAGEMENT
    // ========================================

    // 1. Membership Plan Index
    public async Task<List<MembershipPlanViewModel>> GetAllPlansAsync()
    {
        return await _context.MembershipPlans
            .Where(x => x.DeletedAt == null)
            .Select(x => new MembershipPlanViewModel
            {
                MembershipPlanId = x.MembershipPlanId,
                PlanName = x.PlanName,
                MembershipType = x.MembershipType,
                DurationMonths = x.DurationMonths,
                MembershipFee = x.MembershipFee,
                FreeMinutes = x.FreeMinutes,
                DiscountPercent = x.DiscountPercent,
                IsActive = x.IsActive
            })
            .ToListAsync();
    }

    // 2. Get Plan By Id
    public async Task<MembershipPlanViewModel?> GetPlanByIdAsync(int id)
    {
        return await _context.MembershipPlans
            .Where(x =>
                x.MembershipPlanId == id &&
                x.DeletedAt == null)
            .Select(x => new MembershipPlanViewModel
            {
                MembershipPlanId = x.MembershipPlanId,
                PlanName = x.PlanName,
                MembershipType = x.MembershipType,
                DurationMonths = x.DurationMonths,
                MembershipFee = x.MembershipFee,
                FreeMinutes = x.FreeMinutes,
                DiscountPercent = x.DiscountPercent,
                IsActive = x.IsActive
            })
            .FirstOrDefaultAsync();
    }

    // 3. Create Membership Plan
    public async Task<string?> CreatePlanAsync(
        MembershipPlanViewModel model)
    {
        var validationError = ValidatePlan(model);

        if (validationError != null)
        {
            return validationError;
        }

        string planName = model.PlanName.Trim();

        bool isDuplicate = await _context.MembershipPlans
            .IgnoreQueryFilters()
            .AnyAsync(x => x.PlanName == planName);

        if (isDuplicate)
        {
            return "Membership plan name already exists.";
        }

        bool hasDifferentDiscount =
            await HasDifferentNormalDiscountAsync(model);

        if (hasDifferentDiscount)
        {
            return "Active normal membership plans must have the same discount percentage.";
        }

        var plan = new MembershipPlan
        {
            PlanName = planName,
            MembershipType = (byte)model.MembershipType,
            DurationMonths = model.DurationMonths,
            MembershipFee = model.MembershipFee,
            FreeMinutes = model.FreeMinutes,
            DiscountPercent = model.DiscountPercent,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.MembershipPlans.Add(plan);

        await _context.SaveChangesAsync();

        return null;
    }

    // 4. Update Membership Plan
    public async Task<string?> UpdatePlanAsync(
        MembershipPlanViewModel model)
    {
        var plan = await _context.MembershipPlans
            .FirstOrDefaultAsync(x =>
                x.MembershipPlanId == model.MembershipPlanId &&
                x.DeletedAt == null);

        if (plan == null)
        {
            return "Membership plan not found.";
        }

        var validationError = ValidatePlan(model);

        if (validationError != null)
        {
            return validationError;
        }

        string planName = model.PlanName.Trim();

        bool isDuplicate = await _context.MembershipPlans
            .IgnoreQueryFilters()
            .AnyAsync(x =>
                x.PlanName == planName &&
                x.MembershipPlanId != model.MembershipPlanId);

        if (isDuplicate)
        {
            return "Membership plan name already exists.";
        }

        bool hasImportantChanges =
            plan.MembershipType != model.MembershipType ||
            plan.DurationMonths != model.DurationMonths;

        if (hasImportantChanges)
        {
            bool isUsed = await IsPlanUsedAsync(
                plan.MembershipPlanId);

            if (isUsed)
            {
                return "Cannot change the type or duration of a plan that has already been used.";
            }
        }

        bool hasDifferentDiscount =
            await HasDifferentNormalDiscountAsync(model);

        if (hasDifferentDiscount)
        {
            return "Active normal membership plans must have the same discount percentage.";
        }

        plan.PlanName = planName;
        plan.MembershipType = (byte)model.MembershipType;
        plan.DurationMonths = model.DurationMonths;
        plan.MembershipFee = model.MembershipFee;
        plan.FreeMinutes = model.FreeMinutes;
        plan.DiscountPercent = model.DiscountPercent;
        plan.IsActive = model.IsActive;
        plan.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 5. Soft Delete Membership Plan
    public async Task<string?> DeletePlanAsync(int id)
    {
        var plan = await _context.MembershipPlans
            .FirstOrDefaultAsync(x =>
                x.MembershipPlanId == id &&
                x.DeletedAt == null);

        if (plan == null)
        {
            return "Membership plan not found.";
        }

        bool isUsed = await IsPlanUsedAsync(id);

        if (isUsed)
        {
            return "Cannot delete a plan that has already been used. Please deactivate it instead.";
        }

        plan.IsActive = false;
        plan.DeletedAt = DateTime.UtcNow;
        plan.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // ========================================
    // LESSON 6 - PRIVATE HELPER METHODS
    // ========================================

    // 6. Membership Plan Validation
    private string? ValidatePlan(
        MembershipPlanViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.PlanName))
        {
            return "Plan name is required.";
        }

        if (model.PlanName.Trim().Length > 100)
        {
            return "Plan name cannot exceed 100 characters.";
        }

        if (model.MembershipType < 1 ||
            model.MembershipType > 3)
        {
            return "Invalid membership type.";
        }

        if (model.DurationMonths != 1 &&
            model.DurationMonths != 3 &&
            model.DurationMonths != 6 &&
            model.DurationMonths != 12)
        {
            return "Duration must be 1, 3, 6 or 12 months.";
        }

        if (model.MembershipFee < 0 ||
            model.MembershipFee > 9999999999999999.99m)
        {
            return "Invalid membership fee.";
        }

        if (model.FreeMinutes < 0)
        {
            return "Free minutes cannot be negative.";
        }

        if (model.DiscountPercent < 0 ||
            model.DiscountPercent > 100)
        {
            return "Discount must be between 0 and 100.";
        }

        if (Math.Round(model.MembershipFee, 2) != model.MembershipFee ||
            Math.Round(model.DiscountPercent, 2) != model.DiscountPercent)
        {
            return "Only two decimal places are allowed.";
        }

        return null;
    }

    // 7. Check Whether Plan Has Been Used
    private async Task<bool> IsPlanUsedAsync(int planId)
    {
        return await _context.Set<Membership>()
            .IgnoreQueryFilters()
            .AnyAsync(x =>
                x.MembershipPlanId == planId);
    }

    // 8. Check Normal Membership Discount
    private async Task<bool> HasDifferentNormalDiscountAsync(
        MembershipPlanViewModel model)
    {
        if (model.MembershipType != 1 ||
            !model.IsActive)
        {
            return false;
        }

        return await _context.MembershipPlans
            .AnyAsync(x =>
                x.MembershipType == 1 &&
                x.IsActive &&
                x.DeletedAt == null &&
                x.MembershipPlanId != model.MembershipPlanId &&
                x.DiscountPercent != model.DiscountPercent);
    }

    // ========================================
    // LESSON 7 - BASIC MEMBERSHIP MANAGEMENT
    // ========================================

    // 9. Membership Index
    public async Task<List<MembershipViewModel>> GetAllMembershipsAsync()
    {
        var memberships = await _context.Set<Membership>()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        var vehicles = await _context.Vehicles
            .IgnoreQueryFilters()
            .ToListAsync();

        var plans = await _context.MembershipPlans
            .IgnoreQueryFilters()
            .ToListAsync();

        var result = new List<MembershipViewModel>();

        foreach (var membership in memberships)
        {
            var vehicle = vehicles.FirstOrDefault(x =>
                x.VehicleId == membership.VehicleId);

            var plan = plans.FirstOrDefault(x =>
                x.MembershipPlanId == membership.MembershipPlanId);

            if (vehicle == null || plan == null)
            {
                continue;
            }

            var model = new MembershipViewModel
            {
                ParkingMembershipId = membership.ParkingMembershipId,
                VehicleId = membership.VehicleId,
                MembershipPlanId = membership.MembershipPlanId,
                ReservedParkingSpotId = membership.ReservedParkingSpotId,

                PlateNumber = vehicle.PlateNumber,
                PlanName = plan.PlanName,
                MembershipType = plan.MembershipType,

                AgreedFee = membership.AgreedFee,
                AgreedFreeMinutes = membership.AgreedFreeMinutes,
                AgreedDiscountPercent = membership.AgreedDiscountPercent,

                StartDate = membership.StartDate,
                ExpiryDate = membership.ExpiryDate,
                MembershipStatus = membership.MembershipStatus
            };

            result.Add(model);
        }

        return result;
    }

    // ========================================
    // MEMBERSHIP PURCHASE
    // ========================================

    // 10. Vehicle Dropdown
    public async Task<IEnumerable<SelectListItem>> GetPurchaseVehiclesAsync()
    {
        var customerIds = await _context.Set<Customer>()
            .Where(x => x.DeletedAt == null)
            .Select(x => x.CustomerId)
            .ToListAsync();

        return await _context.Vehicles
            .Where(x =>
                x.DeletedAt == null &&
                x.CustomerId != null &&
                customerIds.Contains(x.CustomerId.Value))
            .OrderBy(x => x.PlateNumber)
            .Select(x => new SelectListItem
            {
                Value = x.VehicleId.ToString(),
                Text = x.PlateNumber
            })
            .ToListAsync();
    }

    // 11. Membership Plan Dropdown
    public async Task<IEnumerable<SelectListItem>> GetPurchasePlansAsync()
    {
        return await _context.MembershipPlans
            .Where(x =>
                x.IsActive &&
                x.DeletedAt == null &&
                x.MembershipFee > 0 &&
                (x.MembershipType == 1 ||
                 x.MembershipType == 2 ||
                 x.MembershipType == 3))
            .OrderBy(x => x.PlanName)
            .Select(x => new SelectListItem
            {
                Value = x.MembershipPlanId.ToString(),
                Text = x.PlanName + " - " +
                       x.MembershipFee.ToString() + " MMK"
            })
            .ToListAsync();
    }

    // 12. Create Membership
    public async Task<string?> CreateMembershipAsync(
        MembershipPurchaseViewModel model,
        string userId)
    {
        // 1. Check logged-in user
        if (string.IsNullOrWhiteSpace(userId))
        {
            return "Invalid user.";
        }

        // 2. Find vehicle
        var vehicle = await _context.Vehicles
            .FirstOrDefaultAsync(x =>
                x.VehicleId == model.VehicleId &&
                x.DeletedAt == null);

        if (vehicle == null)
        {
            return "Please select a valid vehicle.";
        }

        // 3. Check customer
        if (vehicle.CustomerId == null)
        {
            return "Vehicle must have a registered customer.";
        }

        bool customerExists = await _context.Set<Customer>()
            .AnyAsync(x =>
                x.CustomerId == vehicle.CustomerId &&
                x.DeletedAt == null);

        if (!customerExists)
        {
            return "Registered customer not found.";
        }

        // 4. Find membership plan
        var plan = await _context.MembershipPlans
            .FirstOrDefaultAsync(x =>
                x.MembershipPlanId == model.MembershipPlanId &&
                x.IsActive &&
                x.DeletedAt == null);

        if (plan == null)
        {
            return "Membership plan is not available.";
        }

        // 5. Check membership type
        if (plan.MembershipType < 1 ||
            plan.MembershipType > 3)
        {
            return "Invalid membership type.";
        }

        // 6. Check membership fee
        if (plan.MembershipFee <= 0)
        {
            return "Membership fee must be greater than zero.";
        }

        // 7. Check existing membership
        bool hasMembership = await _context.Set<Membership>()
            .AnyAsync(x =>
                x.VehicleId == model.VehicleId &&
                (x.MembershipStatus == "Active" ||
                 x.MembershipStatus == "Pending" ||
                 x.MembershipStatus == "Suspended"));

        if (hasMembership)
        {
            return "This vehicle already has an existing membership.";
        }

        // 8. Owned parking spot assignment
        int? reservedSpotId = null;

        if (plan.MembershipType == 3)
        {
            if (model.ReservedParkingSpotId == null ||
                model.ReservedParkingSpotId <= 0)
            {
                return "Please select an owned parking spot.";
            }

            int spotId = model.ReservedParkingSpotId.Value;

            // Find parking spot
            var spot = await _context.Set<ParkingSpot>()
                .FirstOrDefaultAsync(x =>
                    x.ParkingSpotId == spotId &&
                    x.DeletedAt == null);

            if (spot == null)
            {
                return "Parking spot not found.";
            }

            // Check owned spot type
            if (spot.SpotType != 3)
            {
                return "Please select an owned parking spot.";
            }

            // Check spot availability
            if (spot.SpotStatus != "Available" ||
                !spot.IsAvailableForUse)
            {
                return "Selected parking spot is not available.";
            }

            // Check active zone and floor
            bool validLocation = await _context.Set<ParkingSpot>()
                .AnyAsync(x =>
                    x.ParkingSpotId == spotId &&
                    x.ParkingZone.IsActive &&
                    x.ParkingZone.DeletedAt == null &&
                    x.ParkingZone.ParkingFloor.IsActive &&
                    x.ParkingZone.ParkingFloor.DeletedAt == null);

            if (!validLocation)
            {
                return "Parking zone or floor is not available.";
            }

            // Check parked car
            bool hasParkedCar = await _context.ParkingSessions
                .AnyAsync(x =>
                    x.ParkingSpotId == spotId &&
                    x.SessionStatus == "Active");

            if (hasParkedCar)
            {
                return "Selected parking spot is currently occupied.";
            }

            // Check membership assignment
            bool isAssigned = await _context.Set<Membership>()
                .AnyAsync(x =>
                    x.ReservedParkingSpotId == spotId &&
                    (x.MembershipStatus == "Active" ||
                     x.MembershipStatus == "Pending" ||
                     x.MembershipStatus == "Suspended"));

            if (isAssigned)
            {
                return "Selected parking spot is already assigned.";
            }

            reservedSpotId = spotId;
        }
        else
        {
            if (model.ReservedParkingSpotId != null)
            {
                return "Only owned memberships can have a reserved parking spot.";
            }
        }

        // 9. Calculate provisional dates
        DateTime now = DateTime.UtcNow;

        // 10. Create pending membership
        var membership = new Membership
        {
            VehicleId = model.VehicleId,
            MembershipPlanId = plan.MembershipPlanId,
            ReservedParkingSpotId = reservedSpotId,

            AgreedFee = plan.MembershipFee,
            AgreedFreeMinutes = plan.FreeMinutes,
            AgreedDiscountPercent = plan.DiscountPercent,

            StartDate = now,
            ExpiryDate = now.AddMonths(plan.DurationMonths),

            MembershipStatus = "Pending",
            SoldByUserId = userId,
            CreatedAt = now
        };

        _context.Set<Membership>().Add(membership);

        await _context.SaveChangesAsync();

        return null;
    }

    // ========================================
    // ACTIVE MEMBERSHIP VALIDATION
    // ========================================

    // 13. Active Membership Validation
    public async Task<bool> HasActiveMembershipAsync(int vehicleId)
    {
        DateTime now = DateTime.UtcNow;

        return await _context.Set<Membership>()
            .AnyAsync(x =>
                x.VehicleId == vehicleId &&
                x.MembershipStatus == "Active" &&
                x.StartDate <= now &&
                x.ExpiryDate > now);
    }

    // ========================================
    // OWNED PARKING SPOT MANAGEMENT
    // ========================================

    // 14. Owned Parking Spot Dropdown
    public async Task<IEnumerable<SelectListItem>> GetAvailableOwnedSpotsAsync()
    {
        // 1. Get assigned spot IDs
        var assignedSpotIds = await _context.Set<Membership>()
            .Where(x =>
                x.ReservedParkingSpotId != null &&
                (x.MembershipStatus == "Active" ||
                 x.MembershipStatus == "Pending" ||
                 x.MembershipStatus == "Suspended"))
            .Select(x => x.ReservedParkingSpotId.Value)
            .ToListAsync();

        // 2. Get occupied spot IDs
        var occupiedSpotIds = await _context.ParkingSessions
            .Where(x => x.SessionStatus == "Active")
            .Select(x => x.ParkingSpotId)
            .ToListAsync();

        // 3. Get available owned spots
        return await _context.Set<ParkingSpot>()
            .Where(x =>
                x.SpotType == 3 &&
                x.DeletedAt == null &&
                x.SpotStatus == "Available" &&
                x.IsAvailableForUse)

            .Where(x =>
                x.ParkingZone.IsActive &&
                x.ParkingZone.DeletedAt == null &&
                x.ParkingZone.ParkingFloor.IsActive &&
                x.ParkingZone.ParkingFloor.DeletedAt == null)

            .Where(x =>
                !assignedSpotIds.Contains(x.ParkingSpotId) &&
                !occupiedSpotIds.Contains(x.ParkingSpotId))

            .OrderBy(x => x.SpotNumber)
            .Select(x => new SelectListItem
            {
                Value = x.ParkingSpotId.ToString(),

                Text = x.SpotNumber + " - " +
                       x.ParkingZone.ParkingFloor.FloorName + " - " +
                       x.ParkingZone.ZoneName
            })
            .ToListAsync();
    }

    // 15. Reserved Parking Spot List
    public async Task<List<ReservedSpotViewModel>> GetReservedSpotsAsync()
    {
        // 1. Get all owned spots
        var spots = await _context.Set<ParkingSpot>()
            .Where(x =>
                x.SpotType == 3 &&
                x.DeletedAt == null)
            .OrderBy(x => x.SpotNumber)
            .Select(x => new ReservedSpotViewModel
            {
                ParkingSpotId = x.ParkingSpotId,
                SpotNumber = x.SpotNumber,
                FloorName = x.ParkingZone.ParkingFloor.FloorName,
                ZoneName = x.ParkingZone.ZoneName,
                SpotStatus = x.SpotStatus,
                IsAvailableForUse = x.IsAvailableForUse
            })
            .ToListAsync();

        // 2. Get assigned memberships
        var memberships = await _context.Set<Membership>()
            .Where(x =>
                x.ReservedParkingSpotId != null &&
                (x.MembershipStatus == "Active" ||
                 x.MembershipStatus == "Pending" ||
                 x.MembershipStatus == "Suspended"))
            .ToListAsync();

        // 3. Get vehicles
        var vehicles = await _context.Vehicles
            .IgnoreQueryFilters()
            .ToListAsync();

        // 4. Create result list
        var result = new List<ReservedSpotViewModel>();

        // 5. Check membership assignments
        foreach (var spot in spots)
        {
            var assignedMemberships = memberships
                .Where(x =>
                    x.ReservedParkingSpotId == spot.ParkingSpotId)
                .ToList();

            if (assignedMemberships.Count == 0)
            {
                result.Add(spot);

                continue;
            }

            foreach (var membership in assignedMemberships)
            {
                var vehicle = vehicles.FirstOrDefault(x =>
                    x.VehicleId == membership.VehicleId);

                var model = new ReservedSpotViewModel
                {
                    ParkingSpotId = spot.ParkingSpotId,
                    SpotNumber = spot.SpotNumber,
                    FloorName = spot.FloorName,
                    ZoneName = spot.ZoneName,
                    SpotStatus = spot.SpotStatus,
                    IsAvailableForUse = spot.IsAvailableForUse,

                    ParkingMembershipId =
                        membership.ParkingMembershipId,

                    MembershipStatus =
                        membership.MembershipStatus,

                    ExpiryDate = membership.ExpiryDate
                };

                if (vehicle != null)
                {
                    model.PlateNumber = vehicle.PlateNumber;
                }

                result.Add(model);
            }
        }

        return result;
    }

    // ========================================
    // MEMBERSHIP DETAILS
    // ========================================

    // 16. Membership Details
    public async Task<MembershipViewModel?> GetMembershipByIdAsync(int id)
    {
        // 1. Find membership
        var membership = await _context.Set<Membership>()
            .FirstOrDefaultAsync(x =>
                x.ParkingMembershipId == id);

        if (membership == null)
        {
            return null;
        }

        // 2. Find vehicle
        var vehicle = await _context.Vehicles
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x =>
                x.VehicleId == membership.VehicleId);

        // 3. Find membership plan
        var plan = await _context.MembershipPlans
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x =>
                x.MembershipPlanId == membership.MembershipPlanId);

        if (vehicle == null || plan == null)
        {
            return null;
        }

        // 4. Return membership details
        return new MembershipViewModel
        {
            ParkingMembershipId = membership.ParkingMembershipId,
            VehicleId = membership.VehicleId,
            MembershipPlanId = membership.MembershipPlanId,
            ReservedParkingSpotId = membership.ReservedParkingSpotId,

            PlateNumber = vehicle.PlateNumber,
            PlanName = plan.PlanName,
            MembershipType = plan.MembershipType,

            AgreedFee = membership.AgreedFee,
            AgreedFreeMinutes = membership.AgreedFreeMinutes,
            AgreedDiscountPercent = membership.AgreedDiscountPercent,

            StartDate = membership.StartDate,
            ExpiryDate = membership.ExpiryDate,
            MembershipStatus = membership.MembershipStatus
        };
    }

    // ========================================
    // MEMBERSHIP RENEWAL
    // ========================================

    // 17. Membership Renewal
    public async Task<string?> RenewMembershipAsync(
        int id,
        string userId)
    {
        var membership = await _context.Set<Membership>()
            .FirstOrDefaultAsync(x =>
                x.ParkingMembershipId == id);

        if (membership == null)
        {
            return "Membership not found.";
        }

        if (membership.MembershipStatus != "Expired" ||
            membership.ExpiryDate > DateTime.UtcNow)
        {
            return "Only expired memberships can be renewed.";
        }

        var model = new MembershipPurchaseViewModel
        {
            VehicleId = membership.VehicleId,
            MembershipPlanId = membership.MembershipPlanId,
            ReservedParkingSpotId = membership.ReservedParkingSpotId
        };

        return await CreateMembershipAsync(model, userId);
    }

    // ========================================
    // MEMBERSHIP CANCELLATION
    // ========================================

    // 18. Membership Cancellation
    public async Task<string?> CancelMembershipAsync(
        int id,
        string reason,
        string userId)
    {
        // 1. Check user
        if (string.IsNullOrWhiteSpace(userId))
        {
            return "Invalid user.";
        }

        // 2. Check cancellation reason
        if (string.IsNullOrWhiteSpace(reason))
        {
            return "Cancellation reason is required.";
        }

        reason = reason.Trim();

        if (reason.Length > 250)
        {
            return "Cancellation reason cannot exceed 250 characters.";
        }

        // 3. Find membership
        var membership = await _context.Set<Membership>()
            .FirstOrDefaultAsync(x =>
                x.ParkingMembershipId == id);

        if (membership == null)
        {
            return "Membership not found.";
        }

        // 4. Check membership status
        if (membership.MembershipStatus != "Pending")
        {
            return "Only pending memberships can be cancelled.";
        }

        // 5. Cancel membership
        DateTime now = DateTime.UtcNow;

        membership.MembershipStatus = "Cancelled";
        membership.CancellationReason = reason;
        membership.CancelledByUserId = userId;
        membership.CancelledAt = now;
        membership.UpdatedAt = now;

        await _context.SaveChangesAsync();

        return null;
    }

    // ========================================
    // MEMBERSHIP HISTORY
    // ========================================

    // 19. Membership History
    public async Task<List<MembershipViewModel>>
        GetMembershipHistoryAsync(int vehicleId)
    {
        // 1. Get all memberships
        var memberships = await GetAllMembershipsAsync();

        // 2. Get selected vehicle history
        return memberships
            .Where(x => x.VehicleId == vehicleId)
            .ToList();
    }

    // ========================================
    // EXPIRING MEMBERSHIP LIST
    // ========================================

    // 20. Expiring Membership List
    public async Task<List<MembershipViewModel>>
        GetExpiringMembershipsAsync()
    {
        DateTime now = DateTime.UtcNow;

        DateTime reminderDate = now.AddDays(7);

        // 1. Get all memberships
        var memberships = await GetAllMembershipsAsync();

        // 2. Get memberships expiring within 7 days
        return memberships
            .Where(x =>
                x.MembershipStatus == "Active" &&
                x.StartDate <= now &&
                x.ExpiryDate > now &&
                x.ExpiryDate <= reminderDate)
            .OrderBy(x => x.ExpiryDate)
            .ToList();
    }
}
*/