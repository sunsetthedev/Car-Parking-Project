// Note by Thiha: Descriptive lambda parameter names for readability.
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public class ParkingRateService : IParkingRateService
{
    private readonly SmartParkBusinessDbContext _context;

    public ParkingRateService(
        SmartParkBusinessDbContext context)
    {
        _context = context;
    }

    // 1. Index
    public async Task<List<ParkingRateViewModel>> GetAllAsync()
    {
        return await _context.ParkingRates
            .Where(rateItem => rateItem.DeletedAt == null)
            .OrderByDescending(rateItem => rateItem.IsActive)
            .ThenByDescending(rateItem => rateItem.CreatedAt)
            .Select(rateItem => new ParkingRateViewModel
            {
                ParkingRateId = rateItem.ParkingRateId,
                HourlyRate = rateItem.HourlyRate,
                BillingUnitMinutes = rateItem.BillingUnitMinutes,
                LostTicketFee = rateItem.LostTicketFee,
                IsActive = rateItem.IsActive,

                IsUsed = _context.ParkingSessions
                    .IgnoreQueryFilters()
                    .Any(sessionItem => sessionItem.ParkingRateId == rateItem.ParkingRateId)
            })
            .ToListAsync();
    }

    // 2. Get By Id
    public async Task<ParkingRateViewModel?> GetByIdAsync(int id)
    {
        return await _context.ParkingRates
            .Where(rateItem =>
                rateItem.ParkingRateId == id &&
                rateItem.DeletedAt == null)
            .Select(rateItem => new ParkingRateViewModel
            {
                ParkingRateId = rateItem.ParkingRateId,
                HourlyRate = rateItem.HourlyRate,
                BillingUnitMinutes = rateItem.BillingUnitMinutes,
                LostTicketFee = rateItem.LostTicketFee,
                IsActive = rateItem.IsActive,

                IsUsed = _context.ParkingSessions
                    .IgnoreQueryFilters()
                    .Any(sessionItem => sessionItem.ParkingRateId == rateItem.ParkingRateId)
            })
            .FirstOrDefaultAsync();
    }

    // 3. Create
    public async Task<string?> CreateAsync(
        ParkingRateViewModel model)
    {
        // Validate rate
        var validationError = ValidateRate(model);

        if (validationError != null)
        {
            return validationError;
        }

        // Check duplicate parking rate
        bool isDuplicate = await _context.ParkingRates
            .AnyAsync(rateItem =>
                rateItem.HourlyRate == model.HourlyRate &&
                rateItem.BillingUnitMinutes == model.BillingUnitMinutes &&
                rateItem.LostTicketFee == model.LostTicketFee &&
                rateItem.DeletedAt == null);

        if (isDuplicate)
        {
            return "This parking rate already exists.";
        }

        // Check whether any parking rate exists
        bool hasRate = await _context.ParkingRates
            .IgnoreQueryFilters()
            .AnyAsync();

        // First rate is active.
        // Additional rates are inactive.
        var rate = new ParkingRate
        {
            HourlyRate = model.HourlyRate,
            BillingUnitMinutes = model.BillingUnitMinutes,
            LostTicketFee = model.LostTicketFee,
            IsActive = !hasRate,
            CreatedAt = DateTime.UtcNow
        };

        _context.ParkingRates.Add(rate);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return "Unable to create the parking rate. Please refresh and try again.";
        }

        return null;
    }

    // 4. Update
    public async Task<string?> UpdateAsync(
        ParkingRateViewModel model)
    {
        // Find existing rate
        var rate = await _context.ParkingRates
            .FirstOrDefaultAsync(rateItem =>
                rateItem.ParkingRateId == model.ParkingRateId &&
                rateItem.DeletedAt == null);

        if (rate == null)
        {
            return "Parking rate not found.";
        }

        // Validate rate
        var validationError = ValidateRate(model);

        if (validationError != null)
        {
            return validationError;
        }

        // Check whether rate has already been used
        bool isUsed = await IsRateUsedAsync(
            rate.ParkingRateId);

        if (isUsed)
        {
            return "This rate has already been used. Please create a new rate.";
        }

        // Check duplicate parking rate
        // Exclude the current rate
        bool isDuplicate = await _context.ParkingRates
            .AnyAsync(rateItem =>
                rateItem.HourlyRate == model.HourlyRate &&
                rateItem.BillingUnitMinutes == model.BillingUnitMinutes &&
                rateItem.LostTicketFee == model.LostTicketFee &&
                rateItem.ParkingRateId != model.ParkingRateId &&
                rateItem.DeletedAt == null);

        if (isDuplicate)
        {
            return "This parking rate already exists.";
        }

        // Update pricing values
        rate.HourlyRate = model.HourlyRate;
        rate.BillingUnitMinutes = model.BillingUnitMinutes;
        rate.LostTicketFee = model.LostTicketFee;

        // Status is managed separately
        rate.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 5. Soft Delete
    public async Task<string?> DeleteAsync(int id)
    {
        var rate = await _context.ParkingRates
            .FirstOrDefaultAsync(rateItem =>
                rateItem.ParkingRateId == id &&
                rateItem.DeletedAt == null);

        if (rate == null)
        {
            return "Parking rate not found.";
        }

        // Prevent deletion of active rate
        if (rate.IsActive)
        {
            return "Please deactivate the parking rate before deleting.";
        }

        // Prevent deletion of previously used rate
        bool isUsed = await IsRateUsedAsync(id);

        if (isUsed)
        {
            return "Cannot delete a parking rate that has already been used.";
        }

        // Soft Delete
        rate.IsActive = false;
        rate.DeletedAt = DateTime.UtcNow;
        rate.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return null;
    }

    // 6. Manual Activate / Deactivate
    public async Task<string?> ChangeStatusAsync(
        int id, bool isActive)
    {
        var rate = await _context.ParkingRates
            .FirstOrDefaultAsync(rateItem =>
                rateItem.ParkingRateId == id &&
                rateItem.DeletedAt == null);

        if (rate == null)
        {
            return "Parking rate not found.";
        }

        // No status change required
        if (rate.IsActive == isActive)
        {
            return null;
        }

        // Check another active rate before activation
        if (isActive)
        {
            bool hasActiveRate = await _context.ParkingRates
                .IgnoreQueryFilters()
                .AnyAsync(rateItem =>
                    rateItem.IsActive &&
                    rateItem.ParkingRateId != id);

            if (hasActiveRate)
            {
                return "Please deactivate the current active parking rate first.";
            }
        }

        // Change status
        rate.IsActive = isActive;
        rate.UpdatedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return "Unable to change the rate status. Please refresh and try again.";
        }

        return null;
    }

    // 7. Validate Parking Rate
    private string? ValidateRate(
        ParkingRateViewModel model)
    {
        if (model.HourlyRate < 0 ||
            model.HourlyRate > 9999999999999999.99m)
        {
            return "Invalid hourly rate.";
        }

        if (model.BillingUnitMinutes <= 0)
        {
            return "Billing unit must be greater than zero.";
        }

        if (model.LostTicketFee < 0 ||
            model.LostTicketFee > 9999999999999999.99m)
        {
            return "Invalid lost ticket fee.";
        }

        // Maximum two decimal places
        if (Math.Round(model.HourlyRate, 2) != model.HourlyRate ||
            Math.Round(model.LostTicketFee, 2) != model.LostTicketFee)
        {
            return "Only two decimal places are allowed.";
        }

        return null;
    }

    // 8. Check whether rate has been used
    private async Task<bool> IsRateUsedAsync(int rateId)
    {
        return await _context.ParkingSessions
            .IgnoreQueryFilters()
            .AnyAsync(sessionItem => sessionItem.ParkingRateId == rateId);
    }
}