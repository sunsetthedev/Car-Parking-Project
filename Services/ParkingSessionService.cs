using Car_Parking_Project.Interfaces;
using Car_Parking_Project.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;

namespace Car_Parking_Project.Services;

public class ParkingSessionService : IParkingSessionService
{
    private readonly SmartParkBusinessDbContext _db;
    private readonly IParkingSpotAssignmentService _spotAssignment;
    private readonly TicketNumberService _ticketNumbers;

    public ParkingSessionService(
        SmartParkBusinessDbContext db,
        IParkingSpotAssignmentService spotAssignment,
        TicketNumberService ticketNumbers)
    {
        _db = db;
        _spotAssignment = spotAssignment;
        _ticketNumbers = ticketNumbers;
    }

    public Task<IReadOnlyList<ActiveParkingViewModel>> GetActiveParkingAsync() =>
        ReadParkingListAsync(activeOnly: true, search: null);

    public Task<IReadOnlyList<ActiveParkingViewModel>> GetHistoryAsync(string? search = null) =>
        ReadParkingListAsync(activeOnly: false, search);

    private async Task<IReadOnlyList<ActiveParkingViewModel>> ReadParkingListAsync(bool activeOnly, string? search)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            return await _db.Database.SqlQuery<ActiveParkingViewModel>($"""
                SELECT ps.ParkingSessionId, ps.TicketNumber, v.PlateNumber,
                       c.CustomerName, d.DriverName, sp.SpotNumber,
                       CASE WHEN ps.ParkingMembershipId IS NULL THEN N'Walk-in rate'
                            WHEN mp.MembershipType = 2 THEN N'VIP'
                            WHEN mp.MembershipType = 3 THEN N'Owned'
                            ELSE N'Normal' END AS ParkingCategory,
                       ps.EntryTime, ps.ExitTime,
                       CAST(CASE WHEN ps.ExitTime IS NULL
                                 THEN DATEDIFF(MINUTE, ps.EntryTime, SYSUTCDATETIME())
                                 ELSE DATEDIFF(MINUTE, ps.EntryTime, ps.ExitTime) END AS int) AS ParkedMinutes,
                       ps.SessionStatus
                FROM dbo.ParkingSessions ps
                INNER JOIN dbo.Vehicles v ON v.VehicleId = ps.VehicleId
                LEFT JOIN dbo.Customers c ON c.CustomerId = v.CustomerId
                LEFT JOIN dbo.Drivers d ON d.DriverId = ps.DriverId
                INNER JOIN dbo.ParkingSpots sp ON sp.ParkingSpotId = ps.ParkingSpotId
                LEFT JOIN dbo.ParkingMemberships pm ON pm.ParkingMembershipId = ps.ParkingMembershipId
                LEFT JOIN dbo.MembershipPlans mp ON mp.MembershipPlanId = pm.MembershipPlanId
                WHERE ({(activeOnly ? 1 : 0)} = 0 OR (ps.SessionStatus = N'Active' AND ps.ExitTime IS NULL))
                  AND (ps.TicketNumber LIKE {"%" + term + "%"} OR v.PlateNumber LIKE {"%" + term + "%"})
                ORDER BY ps.EntryTime DESC
                """).ToListAsync();
        }

        return await _db.Database.SqlQuery<ActiveParkingViewModel>($"""
            SELECT ps.ParkingSessionId, ps.TicketNumber, v.PlateNumber,
                   c.CustomerName, d.DriverName, sp.SpotNumber,
                   CASE WHEN ps.ParkingMembershipId IS NULL THEN N'Walk-in rate'
                        WHEN mp.MembershipType = 2 THEN N'VIP'
                        WHEN mp.MembershipType = 3 THEN N'Owned'
                        ELSE N'Normal' END AS ParkingCategory,
                   ps.EntryTime, ps.ExitTime,
                   CAST(CASE WHEN ps.ExitTime IS NULL
                             THEN DATEDIFF(MINUTE, ps.EntryTime, SYSUTCDATETIME())
                             ELSE DATEDIFF(MINUTE, ps.EntryTime, ps.ExitTime) END AS int) AS ParkedMinutes,
                   ps.SessionStatus
            FROM dbo.ParkingSessions ps
            INNER JOIN dbo.Vehicles v ON v.VehicleId = ps.VehicleId
            LEFT JOIN dbo.Customers c ON c.CustomerId = v.CustomerId
            LEFT JOIN dbo.Drivers d ON d.DriverId = ps.DriverId
            INNER JOIN dbo.ParkingSpots sp ON sp.ParkingSpotId = ps.ParkingSpotId
            LEFT JOIN dbo.ParkingMemberships pm ON pm.ParkingMembershipId = ps.ParkingMembershipId
            LEFT JOIN dbo.MembershipPlans mp ON mp.MembershipPlanId = pm.MembershipPlanId
            WHERE ({(activeOnly ? 1 : 0)} = 0 OR (ps.SessionStatus = N'Active' AND ps.ExitTime IS NULL))
            ORDER BY ps.EntryTime DESC
            """).ToListAsync();
    }

    public async Task<MembershipVerificationViewModel> VerifyMembershipForPlateAsync(string plateNumber)
    {
        var normalized = NormalizePlate(plateNumber);
        var vehicle = await _db.Vehicles.IgnoreQueryFilters().AsNoTracking()
            .Include(x => x.Customer)
            .FirstOrDefaultAsync(x => x.PlateNumber == normalized);

        if (vehicle == null)
        {
            return new MembershipVerificationViewModel
            {
                VehicleFound = false,
                IsWalkIn = true,
                Status = "Walk-in / New vehicle",
                Type = "Walk-in rate",
                AvailableSpots = ToSpotOptions(
                    await _spotAssignment.GetAvailableSpotsAsync(1, null, isWalkIn: true)),
                SpotAvailability = await _spotAssignment.GetSpotAvailabilityAsync(1, null, isWalkIn: true)
            };
        }

        var now = DateTime.UtcNow;
        var membership = await GetActiveMembershipAsync(vehicle.VehicleId, now);
        if (membership != null)
        {
            var type = membership.MembershipType switch
            {
                2 => "VIP",
                3 => "Owned",
                _ => "Normal"
            };

            return new MembershipVerificationViewModel
            {
                VehicleFound = true,
                IsWalkIn = false,
                Status = "Active membership",
                Type = type,
                CustomerName = vehicle.Customer?.CustomerName,
                VehicleDescription = BuildVehicleDescription(vehicle),
                AvailableSpots = ToSpotOptions(
                    await _spotAssignment.GetAvailableSpotsAsync(
                        membership.MembershipType,
                        membership.ReservedParkingSpotId,
                        isWalkIn: false)),
                SpotAvailability = await _spotAssignment.GetSpotAvailabilityAsync(
                    membership.MembershipType,
                    membership.ReservedParkingSpotId,
                    isWalkIn: false)
            };
        }

        var hasExpiredMembership = await _db.Database.SqlQuery<int>($"""
            SELECT TOP (1) CAST(1 AS int) AS Value
            FROM dbo.ParkingMemberships
            WHERE VehicleId = {vehicle.VehicleId}
              AND ExpiryDate < {now}
              AND MembershipStatus IN (N'Active', N'Expired')
            ORDER BY ExpiryDate DESC
            """).FirstOrDefaultAsync();

        return new MembershipVerificationViewModel
        {
            VehicleFound = true,
            IsWalkIn = true,
            Status = hasExpiredMembership == 1 ? "Expired membership" : "No active membership",
            Type = "Walk-in rate",
            CustomerName = vehicle.Customer?.CustomerName,
            VehicleDescription = BuildVehicleDescription(vehicle),
            AvailableSpots = ToSpotOptions(
                await _spotAssignment.GetAvailableSpotsAsync(1, null, isWalkIn: true)),
            SpotAvailability = await _spotAssignment.GetSpotAvailabilityAsync(1, null, isWalkIn: true)
        };
    }

    public async Task<IReadOnlyList<SelectListItem>> GetAssignedDriversForPlateAsync(string plateNumber)
    {
        if (string.IsNullOrWhiteSpace(plateNumber)) return Array.Empty<SelectListItem>();
        var normalized = NormalizePlate(plateNumber);
        var vehicle = await _db.Vehicles.AsNoTracking()
            .Include(v => v.VehicleDrivers).ThenInclude(vd => vd.Driver)
            .FirstOrDefaultAsync(v => v.PlateNumber == normalized);

        if (vehicle == null) return Array.Empty<SelectListItem>();

        return vehicle.VehicleDrivers
            .Where(x => x.DeletedAt == null && x.Driver != null && x.Driver.DeletedAt == null)
            .OrderByDescending(x => x.IsPrimary)
            .ThenBy(x => x.Driver!.DriverName)
            .Select(x => new SelectListItem(
                $"{x.Driver!.DriverName} — {x.Driver.LicenseNumber}" + (x.IsPrimary ? " (Primary)" : string.Empty),
                x.DriverId.ToString()))
            .ToList();
    }

    public async Task<ParkingSession> EnterAsync(
        string plateNumber,
        int? driverId,
        string entryCheckerUserId,
        int? requestedParkingSpotId = null)
    {
        if (string.IsNullOrWhiteSpace(entryCheckerUserId))
            throw new InvalidOperationException("The signed-in Staff account could not be identified. Please sign in again.");

        var now = DateTime.UtcNow;
        var normalizedPlate = NormalizePlate(plateNumber);
        if (normalizedPlate.Length > 20)
            throw new InvalidOperationException("Vehicle plate number cannot exceed 20 characters.");

        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        // Walk-in visitors do not need a Member account or pre-registration.
        // CustomerId is nullable in the supplied SQL schema, so NULL means Walk-in.
        var vehicle = await _db.Vehicles.IgnoreQueryFilters()
            .FirstOrDefaultAsync(v => v.PlateNumber == normalizedPlate);

        if (vehicle == null)
        {
            vehicle = new Vehicle
            {
                CustomerId = null,
                PlateNumber = normalizedPlate,
                VehicleType = "Car",
                CreatedAt = now
            };
            _db.Vehicles.Add(vehicle);
            await _db.SaveChangesAsync();
        }
        else if (vehicle.DeletedAt != null)
        {
            // Reuse the unique plate record rather than creating a duplicate.
            vehicle.DeletedAt = null;
            vehicle.UpdatedAt = now;
            await _db.SaveChangesAsync();
        }

        if (await _db.ParkingSessions.AnyAsync(s =>
                s.VehicleId == vehicle.VehicleId && s.SessionStatus == "Active" && s.ExitTime == null))
            throw new InvalidOperationException("This vehicle already has an active parking session.");

        if (driverId.HasValue)
        {
            var driverIsAssigned = await _db.VehicleDrivers.AnyAsync(x =>
                x.VehicleId == vehicle.VehicleId && x.DriverId == driverId.Value && x.DeletedAt == null);
            if (!driverIsAssigned)
                throw new InvalidOperationException("The selected driver is not actively assigned to this vehicle. Check the Vehicle–Driver assignment.");
        }

        var membership = await GetActiveMembershipAsync(vehicle.VehicleId, now);
        var isWalkIn = membership == null;
        var membershipType = membership?.MembershipType ?? (byte)1;

        var rate = await _db.Database.SqlQuery<ParkingRateSnapshot>($"""
            SELECT TOP (1) ParkingRateId, HourlyRate, LostTicketFee
            FROM dbo.ParkingRates
            WHERE IsActive = 1 AND DeletedAt IS NULL
            ORDER BY CreatedAt DESC, ParkingRateId DESC
            """).FirstOrDefaultAsync();

        if (rate == null)
            throw new InvalidOperationException("No active global parking rate is configured. Ask Admin to configure Parking Rates first.");

        ParkingSpotOptionViewModel? spot;
        if (requestedParkingSpotId.HasValue)
        {
            var availableSpots = await _spotAssignment.GetAvailableSpotsAsync(
                membershipType, membership?.ReservedParkingSpotId, isWalkIn);
            spot = availableSpots.FirstOrDefault(candidate =>
                candidate.ParkingSpotId == requestedParkingSpotId.Value);

            if (spot is null)
                throw new InvalidOperationException(
                    "The selected spot is not available for this vehicle. Refresh the availability list and try again.");

            var isReservedMemberSpot = membershipType == 3 &&
                membership?.ReservedParkingSpotId == spot.ParkingSpotId;
            if (!await _spotAssignment.OccupySpecificSpotAsync(
                    spot.ParkingSpotId,
                    allowReserved: isReservedMemberSpot))
                throw new InvalidOperationException(
                    "The selected spot was just assigned to another vehicle. Choose a different spot or use automatic assignment.");
        }
        else
        {
            spot = await _spotAssignment.AssignAvailableSpotAsync(
                membershipType, membership?.ReservedParkingSpotId, isWalkIn);
        }

        if (spot == null)
        {
            var message = isWalkIn
                ? "No available spot was found in the Walk-in Zone. Ask Admin to configure an active Walk-in Zone with available Standard spots."
                : "No suitable parking spot is currently available for this membership type.";
            throw new InvalidOperationException(message);
        }

        var session = new ParkingSession
        {
            TicketNumber = _ticketNumbers.CreateTicketNumber(),
            VehicleId = vehicle.VehicleId,
            DriverId = driverId,
            ParkingSpotId = spot.ParkingSpotId,
            ParkingMembershipId = membership?.ParkingMembershipId,
            ParkingRateId = rate.ParkingRateId,
            EntryCheckerUserId = entryCheckerUserId,
            EntryTime = now,
            AppliedHourlyRate = rate.HourlyRate,
            AppliedFreeMinutes = membership?.AgreedFreeMinutes ?? 0,
            AppliedDiscountPercent = membership?.AgreedDiscountPercent ?? 0,
            IsTicketLost = false,
            AppliedLostTicketFee = rate.LostTicketFee,
            SessionStatus = "Active",
            CreatedAt = now
        };

        _db.ParkingSessions.Add(session);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return session;
    }

    public async Task<bool> CalculateFeeAsync(int sessionId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        var session = await _db.ParkingSessions.FirstOrDefaultAsync(item =>
            item.ParkingSessionId == sessionId &&
            item.SessionStatus == "Active" &&
            item.ExitTime == null);

        if (session is null || session.IsTicketLost && session.LostTicketApprovedAt is null)
            return false;

        var paymentAlreadyRecorded = await _db.ParkingPayments.AnyAsync(payment =>
            payment.ParkingSessionId == sessionId &&
            payment.PaymentStatus == "Paid");

        if (paymentAlreadyRecorded)
            return false;

        var billingUnitMinutes = await _db.ParkingRates
            .Where(rate => rate.ParkingRateId == session.ParkingRateId)
            .Select(rate => (int?)rate.BillingUnitMinutes)
            .SingleOrDefaultAsync();

        if (billingUnitMinutes is not > 0)
            throw new InvalidOperationException(
                "The parking rate has no valid billing unit. Ask Admin to review the parking rate.");

        var now = DateTime.UtcNow;
        var elapsedMinutes = Math.Max(0, (int)Math.Ceiling((now - session.EntryTime).TotalMinutes));
        var chargeableMinutes = Math.Max(0, elapsedMinutes - session.AppliedFreeMinutes);
        var units = (decimal)Math.Ceiling((decimal)chargeableMinutes / billingUnitMinutes.Value);
        var unitRate = session.AppliedHourlyRate * billingUnitMinutes.Value / 60m;
        var discountedFee = units * unitRate *
            (1m - session.AppliedDiscountPercent / 100m);
        var lostTicketFee = session.IsTicketLost ? session.AppliedLostTicketFee : 0m;

        session.ParkingFee = Math.Round(
            discountedFee + lostTicketFee,
            2,
            MidpointRounding.AwayFromZero);
        session.UpdatedAt = now;

        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }

    public async Task<VehicleExitViewModel?> FindActiveAsync(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier)) return null;
        var term = identifier.Trim();
        return await _db.Database.SqlQuery<VehicleExitViewModel>($"""
            SELECT TOP (1) ps.ParkingSessionId, ps.TicketNumber, v.PlateNumber,
                   c.CustomerName, d.DriverName, sp.SpotNumber, ps.EntryTime, ps.ExitTime,
                   CAST(DATEDIFF(MINUTE, ps.EntryTime, SYSUTCDATETIME()) AS int) AS ParkedMinutes,
                   ps.SessionStatus, ps.IsTicketLost, ps.LostTicketApprovedAt, ps.ParkingFee,
                   ps.AppliedHourlyRate, ps.AppliedFreeMinutes, ps.AppliedDiscountPercent,
                   rate.BillingUnitMinutes, ps.AppliedLostTicketFee,
                   CAST(CASE WHEN ps.ParkingFee = 0 OR EXISTS
                       (SELECT 1 FROM dbo.ParkingPayments payment
                        WHERE payment.ParkingSessionId = ps.ParkingSessionId
                          AND payment.PaymentStatus = N'Paid')
                       THEN 1 ELSE 0 END AS bit) AS IsPaymentCompleted
            FROM dbo.ParkingSessions ps
            INNER JOIN dbo.Vehicles v ON v.VehicleId = ps.VehicleId
            LEFT JOIN dbo.Customers c ON c.CustomerId = v.CustomerId
            LEFT JOIN dbo.Drivers d ON d.DriverId = ps.DriverId
            INNER JOIN dbo.ParkingSpots sp ON sp.ParkingSpotId = ps.ParkingSpotId
            INNER JOIN dbo.ParkingRates rate ON rate.ParkingRateId = ps.ParkingRateId
            WHERE ps.SessionStatus = N'Active' AND ps.ExitTime IS NULL
              AND (ps.TicketNumber = {term} OR v.PlateNumber = {NormalizePlate(term)})
            ORDER BY ps.EntryTime DESC
            """).FirstOrDefaultAsync();
    }

    public async Task<bool> CompleteExitAsync(int sessionId, string cashierUserId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var session = await _db.ParkingSessions.FirstOrDefaultAsync(x =>
            x.ParkingSessionId == sessionId && x.SessionStatus == "Active" && x.ExitTime == null);

        if (session == null) return false;
        if (session.IsTicketLost && session.LostTicketApprovedAt == null) return false;

        // A null fee means the Cashier has not calculated it; a positive fee
        // requires a recorded payment before the spot can be released.
        if (!session.ParkingFee.HasValue) return false;
        if (session.ParkingFee.Value > 0)
        {
            var paymentCompleted = await _db.Database.SqlQuery<int>($"""
                SELECT CASE WHEN EXISTS
                (
                    SELECT 1 FROM dbo.ParkingPayments
                    WHERE ParkingSessionId = {sessionId}
                      AND PaymentStatus = N'Paid'
                ) THEN 1 ELSE 0 END AS Value
                """).FirstAsync();
            if (paymentCompleted != 1) return false;
        }

        int? reservedSpotId = null;
        if (session.ParkingMembershipId.HasValue)
        {
            reservedSpotId = await _db.Database.SqlQuery<int?>($"""
                SELECT ReservedParkingSpotId AS Value
                FROM dbo.ParkingMemberships
                WHERE ParkingMembershipId = {session.ParkingMembershipId.Value}
                """).FirstOrDefaultAsync();
        }

        session.ExitTime = DateTime.UtcNow;
        session.SessionStatus = "Completed";
        session.CashierUserId = cashierUserId;
        session.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        await _spotAssignment.ReleaseSpotAsync(session.ParkingSpotId, reservedSpotId);
        await tx.CommitAsync();
        return true;
    }

    public async Task<VehicleExitViewModel?> GetTicketAsync(int id)
    {
        return await _db.Database.SqlQuery<VehicleExitViewModel>($"""
            SELECT TOP (1) ps.ParkingSessionId, ps.TicketNumber, v.PlateNumber,
                   c.CustomerName, d.DriverName, sp.SpotNumber, ps.EntryTime, ps.ExitTime,
                   CAST(CASE WHEN ps.ExitTime IS NULL THEN DATEDIFF(MINUTE, ps.EntryTime, SYSUTCDATETIME())
                             ELSE DATEDIFF(MINUTE, ps.EntryTime, ps.ExitTime) END AS int) AS ParkedMinutes,
                   ps.SessionStatus, ps.IsTicketLost, ps.LostTicketApprovedAt, ps.ParkingFee,
                   ps.AppliedHourlyRate, ps.AppliedFreeMinutes, ps.AppliedDiscountPercent,
                   rate.BillingUnitMinutes, ps.AppliedLostTicketFee,
                   CAST(CASE WHEN ps.ParkingFee = 0 OR EXISTS
                       (SELECT 1 FROM dbo.ParkingPayments payment
                        WHERE payment.ParkingSessionId = ps.ParkingSessionId
                          AND payment.PaymentStatus = N'Paid')
                       THEN 1 ELSE 0 END AS bit) AS IsPaymentCompleted
            FROM dbo.ParkingSessions ps
            INNER JOIN dbo.Vehicles v ON v.VehicleId = ps.VehicleId
            LEFT JOIN dbo.Customers c ON c.CustomerId = v.CustomerId
            LEFT JOIN dbo.Drivers d ON d.DriverId = ps.DriverId
            INNER JOIN dbo.ParkingSpots sp ON sp.ParkingSpotId = ps.ParkingSpotId
            INNER JOIN dbo.ParkingRates rate ON rate.ParkingRateId = ps.ParkingRateId
            WHERE ps.ParkingSessionId = {id}
            """).FirstOrDefaultAsync();
    }

    public Task<ParkingSession?> GetSessionAsync(int id) => _db.ParkingSessions.AsNoTracking()
        .Include(x => x.Vehicle).ThenInclude(x => x!.Customer)
        .Include(x => x.Driver)
        .FirstOrDefaultAsync(x => x.ParkingSessionId == id);

    public async Task<SpotTransferViewModel?> GetTransferFormAsync(int sessionId)
    {
        var session = await GetSessionAsync(sessionId);
        if (session == null || session.SessionStatus != "Active" || session.ExitTime != null) return null;

        var currentSpot = await _db.Database.SqlQuery<ParkingSpotOptionViewModel>($"""
            SELECT ParkingSpotId, SpotNumber
            FROM dbo.ParkingSpots
            WHERE ParkingSpotId = {session.ParkingSpotId}
            """).FirstOrDefaultAsync();

        var policy = await GetTransferPolicyAsync(session);
        var available = await _spotAssignment.GetAvailableSpotsAsync(
            policy.MembershipType, policy.ReservedParkingSpotId, policy.IsWalkIn);

        return new SpotTransferViewModel
        {
            ParkingSessionId = session.ParkingSessionId,
            TicketNumber = session.TicketNumber,
            PlateNumber = session.Vehicle?.PlateNumber ?? string.Empty,
            CurrentSpotNumber = currentSpot?.SpotNumber,
            AvailableSpots = available
                .Where(x => x.ParkingSpotId != session.ParkingSpotId)
                .Select(x => new SelectListItem($"{x.SpotNumber} (#{x.ParkingSpotId})", x.ParkingSpotId.ToString()))
                .ToList()
        };
    }

    public async Task<bool> TransferSpotAsync(int sessionId, int newSpotId, string? reason)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var session = await _db.ParkingSessions.FirstOrDefaultAsync(x =>
            x.ParkingSessionId == sessionId && x.SessionStatus == "Active" && x.ExitTime == null);

        if (session == null || session.ParkingSpotId == newSpotId) return false;

        var policy = await GetTransferPolicyAsync(session);
        var allowedSpots = await _spotAssignment.GetAvailableSpotsAsync(
            policy.MembershipType, policy.ReservedParkingSpotId, policy.IsWalkIn);
        if (!allowedSpots.Any(x => x.ParkingSpotId == newSpotId)) return false;
        if (!await _spotAssignment.OccupySpecificSpotAsync(newSpotId)) return false;

        var previousSpotId = session.ParkingSpotId;
        session.ParkingSpotId = newSpotId;
        session.UpdatedAt = DateTime.UtcNow;

        // An Owned member's reserved spot follows the transfer. The former
        // reserved spot is released; the new spot becomes Reserved on exit.
        if (!policy.IsWalkIn && policy.MembershipType == 3 && session.ParkingMembershipId.HasValue)
        {
            await _db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.ParkingMemberships
                SET ReservedParkingSpotId = {newSpotId}, UpdatedAt = SYSUTCDATETIME()
                WHERE ParkingMembershipId = {session.ParkingMembershipId.Value}
                """);
        }

        _db.ParkingSpotHistories.Add(new ParkingSpotHistory
        {
            ParkingSessionId = sessionId,
            PreviousSpotId = previousSpotId,
            NewSpotId = newSpotId,
            ChangedAt = DateTime.UtcNow,
            Reason = string.IsNullOrWhiteSpace(reason)
                ? "Staff parking spot transfer"
                : reason.Trim()[..Math.Min(reason.Trim().Length, 200)]
        });

        await _db.SaveChangesAsync();
        await _spotAssignment.ReleaseSpotAsync(previousSpotId, reservedParkingSpotId: null);
        await tx.CommitAsync();
        return true;
    }

    public async Task<IReadOnlyList<SpotTransferHistoryViewModel>> GetTransferHistoryAsync(int sessionId)
    {
        return await _db.Database.SqlQuery<SpotTransferHistoryViewModel>($"""
            SELECT oldSpot.SpotNumber AS PreviousSpotNumber,
                   newSpot.SpotNumber AS NewSpotNumber,
                   history.ChangedAt, history.Reason
            FROM dbo.ParkingSpotHistories history
            INNER JOIN dbo.ParkingSpots oldSpot ON oldSpot.ParkingSpotId = history.PreviousSpotId
            INNER JOIN dbo.ParkingSpots newSpot ON newSpot.ParkingSpotId = history.NewSpotId
            WHERE history.ParkingSessionId = {sessionId}
            ORDER BY history.ChangedAt DESC, history.ParkingSpotHistoryId DESC
            """).ToListAsync();
    }

    public async Task<bool> ReportLostTicketAsync(string identifier)
    {
        var active = await FindActiveAsync(identifier);
        if (active == null) return false;

        var session = await _db.ParkingSessions.FirstOrDefaultAsync(x =>
            x.ParkingSessionId == active.ParkingSessionId && x.SessionStatus == "Active");
        if (session == null || session.IsTicketLost) return false;

        session.IsTicketLost = true;
        session.LostTicketApprovedByUserId = null;
        session.LostTicketApprovedAt = null;
        session.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ApproveLostTicketAsync(int sessionId, string approvedByUserId)
    {
        if (string.IsNullOrWhiteSpace(approvedByUserId)) return false;

        var session = await _db.ParkingSessions.FirstOrDefaultAsync(x =>
            x.ParkingSessionId == sessionId && x.IsTicketLost && x.SessionStatus == "Active" &&
            x.ExitTime == null && x.LostTicketApprovedAt == null);
        if (session == null) return false;

        session.LostTicketApprovedByUserId = approvedByUserId;
        session.LostTicketApprovedAt = DateTime.UtcNow;
        session.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return true;
    }

    private async Task<MembershipSnapshot?> GetActiveMembershipAsync(int vehicleId, DateTime now)
    {
        return await _db.Database.SqlQuery<MembershipSnapshot>($"""
            SELECT TOP (1) pm.ParkingMembershipId, mp.MembershipType,
                   pm.ReservedParkingSpotId, pm.AgreedFreeMinutes, pm.AgreedDiscountPercent
            FROM dbo.ParkingMemberships pm
            INNER JOIN dbo.MembershipPlans mp ON mp.MembershipPlanId = pm.MembershipPlanId
            WHERE pm.VehicleId = {vehicleId}
              AND pm.MembershipStatus = N'Active'
              AND pm.StartDate <= {now} AND pm.ExpiryDate >= {now}
            ORDER BY pm.ExpiryDate DESC, pm.ParkingMembershipId DESC
            """).FirstOrDefaultAsync();
    }

    private async Task<TransferPolicySnapshot> GetTransferPolicyAsync(ParkingSession session)
    {
        if (!session.ParkingMembershipId.HasValue)
            return new TransferPolicySnapshot { MembershipType = 1, IsWalkIn = true };

        var membership = await _db.Database.SqlQuery<TransferPolicySnapshot>($"""
            SELECT TOP (1) mp.MembershipType, pm.ReservedParkingSpotId, CAST(0 AS bit) AS IsWalkIn
            FROM dbo.ParkingMemberships pm
            INNER JOIN dbo.MembershipPlans mp ON mp.MembershipPlanId = pm.MembershipPlanId
            WHERE pm.ParkingMembershipId = {session.ParkingMembershipId.Value}
            """).FirstOrDefaultAsync();

        return membership ?? new TransferPolicySnapshot { MembershipType = 1, IsWalkIn = true };
    }

    private static string NormalizePlate(string plateNumber) =>
        plateNumber.Trim().ToUpperInvariant();

    private static IReadOnlyList<SelectListItem> ToSpotOptions(
        IReadOnlyList<ParkingSpotOptionViewModel> spots)
    {
        return spots
            .Select(spot => new SelectListItem(
                $"{spot.SpotNumber} (#{spot.ParkingSpotId})",
                spot.ParkingSpotId.ToString()))
            .ToList();
    }

    private static string BuildVehicleDescription(Vehicle vehicle)
    {
        var details = new[] { vehicle.VehicleType, vehicle.Brand, vehicle.Model, vehicle.Color }
            .Where(x => !string.IsNullOrWhiteSpace(x));
        return string.Join(" ", details);
    }

}
