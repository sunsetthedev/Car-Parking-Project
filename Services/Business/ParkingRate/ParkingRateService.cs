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
        bool isDuplicate = await IsDuplicateRateAsync(model);

        if (isDuplicate)
        {
            return "This parking rate already exists.";
        }

        // Check whether any parking rate exists
        bool hasRate = await _context.ParkingRates
            .AnyAsync(rateItem => rateItem.DeletedAt == null);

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

        return await SaveChangesSafelyAsync();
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
        bool isDuplicate = await IsDuplicateRateAsync(model, model.ParkingRateId);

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

        return await SaveChangesSafelyAsync();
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

        return await SaveChangesSafelyAsync();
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

        return await SaveChangesSafelyAsync();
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

    // Note by Thiha: Reuse the same duplicate check for Create and Edit.
    private async Task<bool> IsDuplicateRateAsync(ParkingRateViewModel model, int? excludeId = null)
    {
        return await _context.ParkingRates.AnyAsync(rateItem =>
            rateItem.DeletedAt == null &&
            rateItem.HourlyRate == model.HourlyRate &&
            rateItem.BillingUnitMinutes == model.BillingUnitMinutes &&
            rateItem.LostTicketFee == model.LostTicketFee &&
            (!excludeId.HasValue || rateItem.ParkingRateId != excludeId.Value));
    }

    // 8. Check whether rate has been used
    private async Task<bool> IsRateUsedAsync(int rateId)
    {
        return await _context.ParkingSessions
            .IgnoreQueryFilters()
            .AnyAsync(sessionItem => sessionItem.ParkingRateId == rateId);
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
            return "Unable to save the parking rate. Refresh the page before trying again.";
        }
    }
}