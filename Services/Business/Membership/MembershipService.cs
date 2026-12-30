// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public class MembershipService : IMembershipService
{
    // Note by Thiha: Keep existing database status values in one place.
    private const string ActiveStatus = "Active";
    private const string AvailableStatus = "Available";
    private const string CancelledStatus = "Cancelled";
    private const string ExpiredStatus = "Expired";
    private const string PendingStatus = "Pending";
    private const string SuspendedStatus = "Suspended";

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
            .Where(planItem => planItem.DeletedAt == null)
            .OrderBy(planItem => planItem.MembershipType)
            .ThenBy(planItem => planItem.DurationMonths)
            .Select(planItem => new MembershipPlanViewModel
            {
                MembershipPlanId = planItem.MembershipPlanId,
                PlanName = planItem.PlanName,
                MembershipType = planItem.MembershipType,
                DurationMonths = planItem.DurationMonths,
                MembershipFee = planItem.MembershipFee,
                FreeMinutes = planItem.FreeMinutes,
                DiscountPercent = planItem.DiscountPercent,
                IsActive = planItem.IsActive,

                IsUsed = _context.Set<Membership>()
                    .IgnoreQueryFilters()
                    .Any(membershipItem =>
                        membershipItem.MembershipPlanId == planItem.MembershipPlanId)
            })
            .ToListAsync();
    }

    // 2. Get Plan By Id
    public async Task<MembershipPlanViewModel?> GetPlanByIdAsync(int id)
    {
        return await _context.MembershipPlans
            .Where(planItem =>
                planItem.MembershipPlanId == id &&
                planItem.DeletedAt == null)
            .Select(planItem => new MembershipPlanViewModel
            {
                MembershipPlanId = planItem.MembershipPlanId,
                PlanName = planItem.PlanName,
                MembershipType = planItem.MembershipType,
                DurationMonths = planItem.DurationMonths,
                MembershipFee = planItem.MembershipFee,
                FreeMinutes = planItem.FreeMinutes,
                DiscountPercent = planItem.DiscountPercent,
                IsActive = planItem.IsActive,

                IsUsed = _context.Set<Membership>()
                    .IgnoreQueryFilters()
                    .Any(membershipItem =>
                        membershipItem.MembershipPlanId == planItem.MembershipPlanId)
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

        bool isDuplicate = await IsDuplicateNameAsync(planName);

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

        return await SaveChangesSafelyAsync();
    }

    // 4. Update Membership Plan
    public async Task<string?> UpdatePlanAsync(
        MembershipPlanViewModel model)
    {
        var plan = await _context.MembershipPlans
            .FirstOrDefaultAsync(planItem =>
                planItem.MembershipPlanId == model.MembershipPlanId &&
                planItem.DeletedAt == null);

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

        bool isDuplicate = await IsDuplicateNameAsync(planName, model.MembershipPlanId);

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

        return await SaveChangesSafelyAsync();
    }

    // 5. Soft Delete Membership Plan
    public async Task<string?> DeletePlanAsync(int id)
    {
        var plan = await _context.MembershipPlans
            .FirstOrDefaultAsync(planItem =>
                planItem.MembershipPlanId == id &&
                planItem.DeletedAt == null);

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

        return await SaveChangesSafelyAsync();
    }

    // Change Membership Plan Status
    public async Task<string?> ChangePlanStatusAsync(
        int id, bool isActive)
    {
        var plan = await _context.MembershipPlans
            .FirstOrDefaultAsync(planItem =>
                planItem.MembershipPlanId == id &&
                planItem.DeletedAt == null);

        if (plan == null)
        {
            return "Membership plan not found.";
        }

        if (plan.IsActive == isActive)
        {
            return null;
        }

        if (isActive && plan.MembershipType == 1)
        {
            bool hasDifferentDiscount =
                await _context.MembershipPlans
                    .AnyAsync(planItem =>
                        planItem.MembershipPlanId != id &&
                        planItem.MembershipType == 1 &&
                        planItem.IsActive &&
                        planItem.DeletedAt == null &&
                        planItem.DiscountPercent != plan.DiscountPercent);

            if (hasDifferentDiscount)
            {
                return "Active normal membership plans must have the same discount percentage.";
            }
        }

        plan.IsActive = isActive;
        plan.UpdatedAt = DateTime.UtcNow;

        return await SaveChangesSafelyAsync();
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

        if (model.MembershipFee <= 0 ||
            model.MembershipFee > 9999999999999999.99m)
        {
            return "Membership fee must be greater than zero and within the valid range.";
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
            .AnyAsync(membershipItem =>
                membershipItem.MembershipPlanId == planId);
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
            .AnyAsync(planItem =>
                planItem.MembershipType == 1 &&
                planItem.IsActive &&
                planItem.DeletedAt == null &&
                planItem.MembershipPlanId != model.MembershipPlanId &&
                planItem.DiscountPercent != model.DiscountPercent);
    }

    // ========================================
    // LESSON 7 - BASIC MEMBERSHIP MANAGEMENT
    // ========================================

    // 9. Membership Index
    public async Task<List<MembershipViewModel>> GetAllMembershipsAsync()
    {
        var memberships = await _context.Set<Membership>()
            .OrderByDescending(membershipItem => membershipItem.CreatedAt)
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
            var vehicle = vehicles.FirstOrDefault(vehicleItem =>
                vehicleItem.VehicleId == membership.VehicleId);

            var plan = plans.FirstOrDefault(planItem =>
                planItem.MembershipPlanId == membership.MembershipPlanId);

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
            .Where(customerItem => customerItem.DeletedAt == null)
            .Select(customerItem => customerItem.CustomerId)
            .ToListAsync();

        return await _context.Vehicles
            .Where(vehicleItem =>
                vehicleItem.DeletedAt == null &&
                vehicleItem.CustomerId != null &&
                customerIds.Contains(vehicleItem.CustomerId.Value))
            .OrderBy(vehicleItem => vehicleItem.PlateNumber)
            .Select(vehicleItem => new SelectListItem
            {
                Value = vehicleItem.VehicleId.ToString(),
                Text = vehicleItem.PlateNumber
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<SelectListItem>> GetPurchaseVehiclesAsync(int customerId)
    {
        if (customerId <= 0)
            return [];

        return await _context.Vehicles
            .Where(vehicleItem =>
                vehicleItem.DeletedAt == null &&
                vehicleItem.CustomerId == customerId)
            .OrderBy(vehicleItem => vehicleItem.PlateNumber)
            .Select(vehicleItem => new SelectListItem
            {
                Value = vehicleItem.VehicleId.ToString(),
                Text = vehicleItem.PlateNumber
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<SelectListItem>> GetPurchaseCustomersAsync()
    {
        return await _context.Set<Customer>()
            .Where(customerItem =>
                customerItem.DeletedAt == null)
            .OrderBy(customerItem => customerItem.CustomerName)
            .Select(customerItem => new SelectListItem
            {
                Value = customerItem.CustomerId.ToString(),
                Text = customerItem.MemberNumber + " - " +
                       customerItem.CustomerName
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<SelectListItem>> GetCustomerVehiclesAsync(
        string email)
    {
        email = email.Trim();

        return await _context.Vehicles
            .Where(vehicleItem =>
                vehicleItem.DeletedAt == null &&
                vehicleItem.CustomerId != null &&
                vehicleItem.Customer != null &&
                vehicleItem.Customer.DeletedAt == null &&
                vehicleItem.Customer.Email == email)
            .OrderBy(vehicleItem => vehicleItem.PlateNumber)
            .Select(vehicleItem => new SelectListItem
            {
                Value = vehicleItem.VehicleId.ToString(),
                Text = vehicleItem.PlateNumber
            })
            .ToListAsync();
    }

    public async Task<List<MembershipViewModel>> GetCustomerMembershipsAsync(
        string email)
    {
        email = email.Trim();

        return await (
            from membership in _context.Set<Membership>().AsNoTracking()
            join vehicle in _context.Vehicles.AsNoTracking()
                on membership.VehicleId equals vehicle.VehicleId
            join plan in _context.MembershipPlans.AsNoTracking()
                on membership.MembershipPlanId equals plan.MembershipPlanId
            where vehicle.DeletedAt == null
                && vehicle.CustomerId != null
                && vehicle.Customer != null
                && vehicle.Customer.DeletedAt == null
                && vehicle.Customer.Email == email
            orderby membership.CreatedAt descending
            select new MembershipViewModel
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
            })
            .ToListAsync();
    }

    // 11. Membership Plan Dropdown
    public async Task<IEnumerable<SelectListItem>> GetPurchasePlansAsync()
    {
        return await _context.MembershipPlans
            .Where(planItem =>
                planItem.IsActive &&
                planItem.DeletedAt == null &&
                planItem.MembershipFee > 0 &&
                (planItem.MembershipType == 1 ||
                 planItem.MembershipType == 2 ||
                 planItem.MembershipType == 3))
            .OrderBy(planItem => planItem.PlanName)
            .Select(planItem => new SelectListItem
            {
                Value = planItem.MembershipPlanId.ToString(),
                Text = planItem.PlanName + " - " +
                       planItem.MembershipFee.ToString() + " MMK"
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<SelectListItem>> GetCustomerPlansAsync()
    {
        return await _context.MembershipPlans
            .Where(planItem =>
                planItem.IsActive &&
                planItem.DeletedAt == null &&
                planItem.MembershipFee > 0 &&
                planItem.MembershipType != 3)
            .OrderBy(planItem => planItem.PlanName)
            .Select(planItem => new SelectListItem
            {
                Value = planItem.MembershipPlanId.ToString(),
                Text = planItem.PlanName + " - " +
                       planItem.MembershipFee.ToString() + " MMK"
            })
            .ToListAsync();
    }

    public async Task<IEnumerable<SelectListItem>> GetCustomerPaymentMethodsAsync()
    {
        return await _context.PaymentMethods
            .Where(method =>
                method.MethodName == "Cash" &&
                method.IsActive &&
                method.DeletedAt == null)
            .OrderBy(method => method.MethodName)
            .Select(method => new SelectListItem
            {
                Value = method.PaymentMethodId.ToString(),
                Text = method.MethodName
            })
            .ToListAsync();
    }

    // 12. Create Membership
    public async Task<string?> CreateMembershipAsync(
        MembershipPurchaseViewModel model,
        string userId,
        string? customerEmail = null)
    {
        // 1. Check logged-in user
        if (string.IsNullOrWhiteSpace(userId))
        {
            return "Invalid user.";
        }

        await using var transaction = model.CreateNewCustomer
            ? await _context.Database.BeginTransactionAsync()
            : null;

        if (model.PaymentRequestMethod is not ("Cashier" or "Manual"))
        {
            return "Choose a valid membership request method.";
        }

        if (model.PaymentRequestMethod == "Cashier" &&
            model.PaymentMethodId is null)
        {
            return "Choose Cash to submit your membership request.";
        }

        if (model.PaymentMethodId.HasValue &&
            !await _context.PaymentMethods.AnyAsync(method =>
                method.PaymentMethodId == model.PaymentMethodId.Value &&
                method.MethodName == "Cash" &&
                method.IsActive &&
                method.DeletedAt == null))
        {
            return "Cash is currently the only membership payment option. KBZ Pay will be enabled when the real merchant QR is configured.";
        }

        // 2. Resolve vehicle, or prepare a cashier-created customer and vehicle.
        Vehicle? vehicle = null;

        if (!model.CreateNewCustomer)
        {
            if (!model.ExistingCustomerId.HasValue ||
                model.ExistingCustomerId <= 0)
            {
                return "Please select a customer.";
            }

            vehicle = await _context.Vehicles
                .FirstOrDefaultAsync(vehicleItem =>
                    vehicleItem.VehicleId == model.VehicleId &&
                    vehicleItem.DeletedAt == null);

            if (vehicle == null)
            {
                return "Please select a valid vehicle.";
            }

            if (!string.IsNullOrWhiteSpace(customerEmail))
            {
                bool vehicleBelongsToCustomer = await _context.Vehicles
                    .AnyAsync(vehicleItem =>
                        vehicleItem.VehicleId == model.VehicleId &&
                        vehicleItem.DeletedAt == null &&
                        vehicleItem.CustomerId != null &&
                        vehicleItem.Customer != null &&
                        vehicleItem.Customer.DeletedAt == null &&
                        vehicleItem.Customer.Email == customerEmail.Trim());

                if (!vehicleBelongsToCustomer)
                {
                    return "Select a vehicle registered to your customer account.";
                }
            }

            if (vehicle.CustomerId == null)
            {
                return "Vehicle must have a registered customer.";
            }

            if (vehicle.CustomerId != model.ExistingCustomerId)
            {
                return "The selected vehicle does not belong to the selected customer.";
            }

            bool customerExists = await _context.Set<Customer>()
                .AnyAsync(customerItem =>
                    customerItem.CustomerId == vehicle.CustomerId &&
                    customerItem.DeletedAt == null);

            if (!customerExists)
            {
                return "Registered customer not found.";
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(model.NewCustomerName))
            {
                return "Please enter the customer name.";
            }

            if (string.IsNullOrWhiteSpace(model.NewCustomerPhoneNumber))
            {
                return "Please enter the customer phone number.";
            }

            if (string.IsNullOrWhiteSpace(model.NewVehiclePlateNumber))
            {
                return "Please enter the vehicle plate number.";
            }

            string plateNumber = model.NewVehiclePlateNumber.Trim().ToUpperInvariant();

            bool plateExists = await _context.Vehicles
                .AnyAsync(vehicleItem =>
                    vehicleItem.PlateNumber.ToUpper() == plateNumber &&
                    vehicleItem.DeletedAt == null);

            if (plateExists)
            {
                return "This plate number is already registered.";
            }
        }

        // 4. Find membership plan
        var plan = await _context.MembershipPlans
            .FirstOrDefaultAsync(planItem =>
                planItem.MembershipPlanId == model.MembershipPlanId &&
                planItem.IsActive &&
                planItem.DeletedAt == null);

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

        if (!string.IsNullOrWhiteSpace(customerEmail) &&
            plan.MembershipType == 3)
        {
            return "Owned parking memberships can only be purchased by a cashier.";
        }

        // 6. Check membership fee
        if (plan.MembershipFee <= 0)
        {
            return "Membership fee must be greater than zero.";
        }

        // 7. Check existing membership
        bool hasMembership = vehicle != null && await _context.Set<Membership>()
            .AnyAsync(membershipItem =>
                membershipItem.VehicleId == vehicle.VehicleId &&
                (membershipItem.MembershipStatus == ActiveStatus ||
                 membershipItem.MembershipStatus == PendingStatus ||
                 membershipItem.MembershipStatus == SuspendedStatus));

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
                .FirstOrDefaultAsync(spotItem =>
                    spotItem.ParkingSpotId == spotId &&
                    spotItem.DeletedAt == null);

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
            if (spot.SpotStatus != AvailableStatus ||
                !spot.IsAvailableForUse)
            {
                return "Selected parking spot is not available.";
            }

            // Check active zone and floor
            bool validLocation = await _context.Set<ParkingSpot>()
                .AnyAsync(spotItem =>
                    spotItem.ParkingSpotId == spotId &&
                    spotItem.ParkingZone.IsActive &&
                    spotItem.ParkingZone.DeletedAt == null &&
                    spotItem.ParkingZone.ParkingFloor.IsActive &&
                    spotItem.ParkingZone.ParkingFloor.DeletedAt == null);

            if (!validLocation)
            {
                return "Parking zone or floor is not available.";
            }

            // Check parked car
            bool hasParkedCar = await _context.ParkingSessions
                .AnyAsync(sessionItem =>
                    sessionItem.ParkingSpotId == spotId &&
                    sessionItem.SessionStatus == ActiveStatus);

            if (hasParkedCar)
            {
                return "Selected parking spot is currently occupied.";
            }

            // Check membership assignment
            bool isAssigned = await _context.Set<Membership>()
                .AnyAsync(membershipItem =>
                    membershipItem.ReservedParkingSpotId == spotId &&
                    (membershipItem.MembershipStatus == ActiveStatus ||
                     membershipItem.MembershipStatus == PendingStatus ||
                     membershipItem.MembershipStatus == SuspendedStatus));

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

        DateTime now = DateTime.UtcNow;

        // 9. Create the customer and vehicle for a cashier-created account.
        if (model.CreateNewCustomer)
        {
            var customer = new Customer
            {
                MemberNumber = $"SPK-{Guid.NewGuid():N}".Substring(0, 30),
                CustomerName = model.NewCustomerName!.Trim(),
                PhoneNumber = model.NewCustomerPhoneNumber!.Trim(),
                Email = string.IsNullOrWhiteSpace(model.NewCustomerEmail)
                    ? null
                    : model.NewCustomerEmail.Trim(),
                Address = string.IsNullOrWhiteSpace(model.NewCustomerAddress)
                    ? null
                    : model.NewCustomerAddress.Trim(),
                CreatedAt = now
            };

            _context.Customers.Add(customer);

            try
            {
                await _context.SaveChangesAsync();

                vehicle = new Vehicle
                {
                    CustomerId = customer.CustomerId,
                    PlateNumber = model.NewVehiclePlateNumber!.Trim().ToUpperInvariant(),
                    VehicleType = string.IsNullOrWhiteSpace(model.NewVehicleType)
                        ? null
                        : model.NewVehicleType.Trim(),
                    Brand = string.IsNullOrWhiteSpace(model.NewVehicleBrand)
                        ? null
                        : model.NewVehicleBrand.Trim(),
                    Model = string.IsNullOrWhiteSpace(model.NewVehicleModel)
                        ? null
                        : model.NewVehicleModel.Trim(),
                    Color = string.IsNullOrWhiteSpace(model.NewVehicleColor)
                        ? null
                        : model.NewVehicleColor.Trim(),
                    CreatedAt = now
                };

                _context.Vehicles.Add(vehicle);
                await _context.SaveChangesAsync();

                model.VehicleId = vehicle.VehicleId;
            }
            catch (DbUpdateException)
            {
                if (transaction != null)
                {
                    await transaction.RollbackAsync();
                }

                _context.ChangeTracker.Clear();
                return "Unable to create the customer account or vehicle. Refresh the page before trying again.";
            }
        }

        bool activateImmediately =
            model.ActivateImmediately &&
            string.IsNullOrWhiteSpace(customerEmail) &&
            model.PaymentMethodId.HasValue;

        // 10. Create the membership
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

            MembershipStatus = activateImmediately
                ? ActiveStatus
                : PendingStatus,
            SoldByUserId = userId,
            CreatedAt = now
        };

        _context.Set<Membership>().Add(membership);

        try
        {
            await _context.SaveChangesAsync();

            if (activateImmediately)
            {
                _context.MembershipPayments.Add(new MembershipPayment
                {
                    ReceiptId = $"SPK-{Guid.NewGuid():N}",
                    ParkingMembershipId = membership.ParkingMembershipId,
                    PaymentMethodId = model.PaymentMethodId!.Value,
                    Amount = plan.MembershipFee,
                    PaymentDate = now,
                    PaymentStatus = "Paid",
                    TransactionReference = "Cashier immediate activation",
                    ReceivedByUserId = userId
                });

                if (reservedSpotId.HasValue)
                {
                    var ownedSpot = await _context.ParkingSpots
                        .FirstOrDefaultAsync(spot =>
                            spot.ParkingSpotId == reservedSpotId.Value &&
                            spot.DeletedAt == null);

                    if (ownedSpot is null)
                    {
                        if (transaction != null)
                            await transaction.RollbackAsync();
                        _context.ChangeTracker.Clear();
                        return "The owned parking slot is no longer available.";
                    }

                    ownedSpot.SpotStatus = "Reserved";
                    ownedSpot.IsAvailableForUse = true;
                    ownedSpot.UpdatedAt = now;
                }

                await _context.SaveChangesAsync();
            }

            if (transaction != null)
            {
                await transaction.CommitAsync();
            }

            return null;
        }
        catch (DbUpdateException)
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync();
            }

            _context.ChangeTracker.Clear();
            return "Unable to save the membership or create the customer account. Refresh the page before trying again.";
        }
    }

    // ========================================
    // ACTIVE MEMBERSHIP VALIDATION
    // ========================================

    // 13. Active Membership Validation
    public async Task<bool> HasActiveMembershipAsync(int vehicleId)
    {
        DateTime now = DateTime.UtcNow;

        return await _context.Set<Membership>()
            .AnyAsync(membershipItem =>
                membershipItem.VehicleId == vehicleId &&
                membershipItem.MembershipStatus == ActiveStatus &&
                membershipItem.StartDate <= now &&
                membershipItem.ExpiryDate > now);
    }

    // ========================================
    // OWNED PARKING SPOT MANAGEMENT
    // ========================================

    // 14. Owned Parking Spot Dropdown
    public async Task<IEnumerable<SelectListItem>> GetAvailableOwnedSpotsAsync()
    {
        // 1. Get assigned spot IDs
        var assignedSpotIds = await _context.Set<Membership>()
            .Where(membershipItem =>
                membershipItem.ReservedParkingSpotId != null &&
                (membershipItem.MembershipStatus == ActiveStatus ||
                 membershipItem.MembershipStatus == PendingStatus ||
                 membershipItem.MembershipStatus == SuspendedStatus))
            .Select(membershipItem => membershipItem.ReservedParkingSpotId.GetValueOrDefault())
            .ToListAsync();

        // 2. Get occupied spot IDs
        var occupiedSpotIds = await _context.ParkingSessions
            .Where(sessionItem => sessionItem.SessionStatus == ActiveStatus)
            .Select(sessionItem => sessionItem.ParkingSpotId)
            .ToListAsync();

        // 3. Get available owned spots
        return await _context.Set<ParkingSpot>()
            .Where(spotItem =>
                spotItem.SpotType == 3 &&
                spotItem.DeletedAt == null &&
                spotItem.SpotStatus == AvailableStatus &&
                spotItem.IsAvailableForUse)

            .Where(spotItem =>
                spotItem.ParkingZone.IsActive &&
                spotItem.ParkingZone.DeletedAt == null &&
                spotItem.ParkingZone.ParkingFloor.IsActive &&
                spotItem.ParkingZone.ParkingFloor.DeletedAt == null)

            .Where(spotItem =>
                !assignedSpotIds.Contains(spotItem.ParkingSpotId) &&
                !occupiedSpotIds.Contains(spotItem.ParkingSpotId))

            .OrderBy(spotItem => spotItem.SpotNumber)
            .Select(spotItem => new SelectListItem
            {
                Value = spotItem.ParkingSpotId.ToString(),

                Text = spotItem.SpotNumber + " - " +
                       spotItem.ParkingZone.ParkingFloor.FloorName + " - " +
                       spotItem.ParkingZone.ZoneName
            })
            .ToListAsync();
    }

    // 15. Reserved Parking Spot List
    public async Task<List<ReservedSpotViewModel>> GetReservedSpotsAsync()
    {
        // 1. Get all owned spots
        var spots = await _context.Set<ParkingSpot>()
            .Where(spotItem =>
                spotItem.SpotType == 3 &&
                spotItem.DeletedAt == null)
            .OrderBy(spotItem => spotItem.SpotNumber)
            .Select(spotItem => new ReservedSpotViewModel
            {
                ParkingSpotId = spotItem.ParkingSpotId,
                SpotNumber = spotItem.SpotNumber,
                FloorName = spotItem.ParkingZone.ParkingFloor.FloorName,
                ZoneName = spotItem.ParkingZone.ZoneName,
                SpotStatus = spotItem.SpotStatus,
                IsAvailableForUse = spotItem.IsAvailableForUse
            })
            .ToListAsync();

        // 2. Get assigned memberships
        var memberships = await _context.Set<Membership>()
            .Where(membershipItem =>
                membershipItem.ReservedParkingSpotId != null &&
                (membershipItem.MembershipStatus == ActiveStatus ||
                 membershipItem.MembershipStatus == PendingStatus ||
                 membershipItem.MembershipStatus == SuspendedStatus))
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
                .Where(membershipItem =>
                    membershipItem.ReservedParkingSpotId == spot.ParkingSpotId)
                .ToList();

            if (assignedMemberships.Count == 0)
            {
                result.Add(spot);

                continue;
            }

            foreach (var membership in assignedMemberships)
            {
                var vehicle = vehicles.FirstOrDefault(vehicleItem =>
                    vehicleItem.VehicleId == membership.VehicleId);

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
            .FirstOrDefaultAsync(membershipItem =>
                membershipItem.ParkingMembershipId == id);

        if (membership == null)
        {
            return null;
        }

        // 2. Find vehicle
        var vehicle = await _context.Vehicles
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(vehicleItem =>
                vehicleItem.VehicleId == membership.VehicleId);

        // 3. Find membership plan
        var plan = await _context.MembershipPlans
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(planItem =>
                planItem.MembershipPlanId == membership.MembershipPlanId);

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
            .FirstOrDefaultAsync(membershipItem =>
                membershipItem.ParkingMembershipId == id);

        if (membership == null)
        {
            return "Membership not found.";
        }

        if (membership.MembershipStatus != ExpiredStatus ||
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
            .FirstOrDefaultAsync(membershipItem =>
                membershipItem.ParkingMembershipId == id);

        if (membership == null)
        {
            return "Membership not found.";
        }

        // 4. Check membership status
        if (membership.MembershipStatus != PendingStatus)
        {
            return "Only pending memberships can be cancelled.";
        }

        // 5. Cancel membership
        DateTime now = DateTime.UtcNow;

        membership.MembershipStatus = CancelledStatus;
        membership.CancellationReason = reason;
        membership.CancelledByUserId = userId;
        membership.CancelledAt = now;
        membership.UpdatedAt = now;

        return await SaveChangesSafelyAsync();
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
            .Where(membershipItem => membershipItem.VehicleId == vehicleId)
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
            .Where(membershipItem =>
                membershipItem.MembershipStatus == ActiveStatus &&
                membershipItem.StartDate <= now &&
                membershipItem.ExpiryDate > now &&
                membershipItem.ExpiryDate <= reminderDate)
            .OrderBy(membershipItem => membershipItem.ExpiryDate)
            .ToList();
    }

    // Note by Thiha: Share duplicate validation between Create and Edit.
    // Deleted names remain reserved because the SQL unique index includes them.
    private async Task<bool> IsDuplicateNameAsync(string planName, int? excludeId = null)
    {
        return await _context.MembershipPlans.IgnoreQueryFilters().AnyAsync(planItem =>
            planItem.PlanName == planName &&
            (!excludeId.HasValue || planItem.MembershipPlanId != excludeId.Value));
    }

    // Note by Thiha: Return a friendly error when a database write fails.
    // null means success; the controller already handles an error string.
    private async Task<string?> SaveChangesSafelyAsync()
    {
        try
        {
            await _context.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException)
        {
            // Discard failed tracked changes before the controller reloads data.
            _context.ChangeTracker.Clear();
            return "Unable to save the membership or membership plan. Refresh the page before trying again.";
        }
    }
}