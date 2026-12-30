using Microsoft.EntityFrameworkCore;
using SmartPark.Data.Business;
using SmartPark.Models.Business;
using SmartPark.ViewModels;

namespace SmartPark.Services.Business;

public sealed class PaymentService(SmartParkBusinessDbContext dbContext)
{
    public async Task<IReadOnlyList<SelectPaymentMethodViewModel>> GetActiveMethodsAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.PaymentMethods
            .AsNoTracking()
            .Where(method =>
                method.MethodName == "Cash" &&
                method.IsActive &&
                method.DeletedAt == null)
            .OrderBy(method => method.MethodName)
            .Select(method => new SelectPaymentMethodViewModel
            {
                PaymentMethodId = method.PaymentMethodId,
                MethodName = method.MethodName
            })
            .ToListAsync(cancellationToken);
    }

    public Task<string?> GetParkingTicketNumberAsync(
        int parkingSessionId,
        CancellationToken cancellationToken = default)
    {
        return dbContext.ParkingSessions
            .AsNoTracking()
            .Where(session => session.ParkingSessionId == parkingSessionId)
            .Select(session => session.TicketNumber)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PaymentTargetViewModel>> GetUnpaidParkingSessionsAsync(
        CancellationToken cancellationToken = default)
    {
        var sessions = await dbContext.ParkingSessions
            .AsNoTracking()
            .Where(session =>
                session.ParkingFee > 0 &&
                !dbContext.ParkingPayments.Any(payment =>
                    payment.ParkingSessionId == session.ParkingSessionId))
            .OrderByDescending(session => session.EntryTime)
            .Select(session => new
            {
                session.ParkingSessionId,
                session.TicketNumber,
                session.ParkingFee,
                PlateNumber = session.Vehicle == null
                    ? "(vehicle unavailable)"
                    : session.Vehicle.PlateNumber
            })
            .ToListAsync(cancellationToken);

        return sessions.Select(session => new PaymentTargetViewModel
        {
            Id = session.ParkingSessionId,
            Description = $"{session.TicketNumber} · {session.PlateNumber}",
            Amount = session.ParkingFee
                ?? throw new InvalidOperationException(
                    "An unpaid parking session was returned without a saved fee.")
        }).ToList();
    }

    public async Task<IReadOnlyList<PaymentTargetViewModel>> GetPendingMembershipsAsync(
        CancellationToken cancellationToken = default)
    {
        var memberships = await dbContext.Memberships
            .AsNoTracking()
            .Where(membership =>
                membership.MembershipStatus == "Pending" &&
                membership.AgreedFee > 0 &&
                !dbContext.MembershipPayments.Any(payment =>
                    payment.ParkingMembershipId == membership.ParkingMembershipId))
            .OrderByDescending(membership => membership.CreatedAt)
            .Select(membership => new
            {
                membership.ParkingMembershipId,
                membership.AgreedFee,
                PlateNumber = dbContext.Vehicles
                    .Where(vehicle => vehicle.VehicleId == membership.VehicleId)
                    .Select(vehicle => vehicle.PlateNumber)
                    .FirstOrDefault(),
                CustomerName = dbContext.Vehicles
                    .Where(vehicle => vehicle.VehicleId == membership.VehicleId)
                    .Select(vehicle => vehicle.Customer!.CustomerName)
                    .FirstOrDefault(),
                PlanName = dbContext.MembershipPlans
                    .Where(plan => plan.MembershipPlanId == membership.MembershipPlanId)
                    .Select(plan => plan.PlanName)
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        return memberships.Select(membership => new PaymentTargetViewModel
        {
            Id = membership.ParkingMembershipId,
            Description = $"{membership.CustomerName ?? "Customer"} · {membership.PlateNumber} · {membership.PlanName}",
            Amount = membership.AgreedFee
        }).ToList();
    }

    public async Task<IReadOnlyList<PaymentRecordViewModel>> GetRecentPaymentsAsync(
        CancellationToken cancellationToken = default)
    {
        var parkingPayments = await (
            from payment in dbContext.ParkingPayments.AsNoTracking()
            join method in dbContext.PaymentMethods.AsNoTracking()
                on payment.PaymentMethodId equals method.PaymentMethodId
            orderby payment.PaymentDate descending
            select new PaymentRecordViewModel
            {
                ReceiptId = payment.ReceiptId,
                PaymentType = "Parking",
                RelatedRecordId = payment.ParkingSessionId,
                Amount = payment.Amount,
                PaymentDate = payment.PaymentDate,
                PaymentStatus = payment.PaymentStatus,
                PaymentMethod = method.MethodName,
                TransactionReference = payment.TransactionReference,
                ReceivedByUserId = payment.ReceivedByUserId
            })
            .Take(100)
            .ToListAsync(cancellationToken);

        var membershipPayments = await (
            from payment in dbContext.MembershipPayments.AsNoTracking()
            join method in dbContext.PaymentMethods.AsNoTracking()
                on payment.PaymentMethodId equals method.PaymentMethodId
            orderby payment.PaymentDate descending
            select new PaymentRecordViewModel
            {
                ReceiptId = payment.ReceiptId,
                PaymentType = "Membership",
                RelatedRecordId = payment.ParkingMembershipId,
                Amount = payment.Amount,
                PaymentDate = payment.PaymentDate,
                PaymentStatus = payment.PaymentStatus,
                PaymentMethod = method.MethodName,
                TransactionReference = payment.TransactionReference,
                ReceivedByUserId = payment.ReceivedByUserId
            })
            .Take(100)
            .ToListAsync(cancellationToken);

        return parkingPayments
            .Concat(membershipPayments)
            .OrderByDescending(payment => payment.PaymentDate)
            .Take(100)
            .ToList();
    }

    public async Task<PaymentCreationResult> CreateAsync(
        PaymentCreateViewModel request,
        string receivedByUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(receivedByUserId))
            return PaymentCreationResult.Failure("A signed-in cashier is required to record a payment.");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

        var methodIsActive = await dbContext.PaymentMethods
            .AnyAsync(
                method => method.PaymentMethodId == request.PaymentMethodId
                    && method.MethodName == "Cash"
                    && method.IsActive
                    && method.DeletedAt == null,
                cancellationToken);

        if (!methodIsActive)
            return PaymentCreationResult.Failure("Choose an active payment method.");

        var receiptId = $"SPK-{Guid.NewGuid():N}";
        var transactionReference = string.IsNullOrWhiteSpace(request.TransactionReference)
            ? null
            : request.TransactionReference.Trim();
        var paymentDate = DateTime.UtcNow;

        if (request.PaymentType == "Parking")
        {
            if (request.ParkingSessionId is not > 0 || request.ParkingMembershipId.HasValue)
                return PaymentCreationResult.Failure("Choose one parking session.");

            var amount = await dbContext.Database
                .SqlQuery<decimal>($"""
                    SELECT TOP (1) ParkingFee AS [Value]
                    FROM dbo.ParkingSessions
                    WHERE ParkingSessionId = {request.ParkingSessionId.Value}
                      AND ParkingFee IS NOT NULL
                      AND ParkingFee > 0
                    """)
                .SingleOrDefaultAsync(cancellationToken);

            if (amount <= 0)
                return PaymentCreationResult.Failure(
                    "The session must have a saved fee greater than zero before payment can be recorded.");

            var alreadyPaid = await dbContext.ParkingPayments
                .AnyAsync(
                    payment => payment.ParkingSessionId == request.ParkingSessionId.Value,
                    cancellationToken);

            if (alreadyPaid)
                return PaymentCreationResult.Failure("A payment is already recorded for that parking session.");

            dbContext.ParkingPayments.Add(new ParkingPayment
            {
                ReceiptId = receiptId,
                ParkingSessionId = request.ParkingSessionId.Value,
                PaymentMethodId = request.PaymentMethodId,
                Amount = amount,
                PaymentDate = paymentDate,
                PaymentStatus = "Paid",
                TransactionReference = transactionReference,
                ReceivedByUserId = receivedByUserId
            });
        }
        else if (request.PaymentType == "Membership")
        {
            if (request.ParkingMembershipId is not > 0 || request.ParkingSessionId.HasValue)
                return PaymentCreationResult.Failure("Choose one membership to record payment for.");

            var membership = await dbContext.Memberships
                .FirstOrDefaultAsync(
                    item => item.ParkingMembershipId == request.ParkingMembershipId.Value,
                    cancellationToken);

            if (membership is null || membership.AgreedFee <= 0)
                return PaymentCreationResult.Failure(
                    "The membership must exist and have an agreed fee greater than zero.");

            if (membership.MembershipStatus != "Pending")
                return PaymentCreationResult.Failure(
                    "Only a pending membership can be paid. Refresh the page and check its current status.");

            var alreadyPaid = await dbContext.MembershipPayments
                .AnyAsync(
                    payment => payment.ParkingMembershipId == request.ParkingMembershipId.Value,
                    cancellationToken);

            if (alreadyPaid)
                return PaymentCreationResult.Failure("A payment is already recorded for that membership.");

            var planDuration = await dbContext.MembershipPlans
                .Where(plan => plan.MembershipPlanId == membership.MembershipPlanId)
                .Select(plan => (int?)plan.DurationMonths)
                .SingleOrDefaultAsync(cancellationToken);

            if (planDuration is not > 0)
                return PaymentCreationResult.Failure(
                    "The membership plan is unavailable. Contact an administrator before recording payment.");

            dbContext.MembershipPayments.Add(new MembershipPayment
            {
                ReceiptId = receiptId,
                ParkingMembershipId = membership.ParkingMembershipId,
                PaymentMethodId = request.PaymentMethodId,
                Amount = membership.AgreedFee,
                PaymentDate = paymentDate,
                PaymentStatus = "Paid",
                TransactionReference = transactionReference,
                ReceivedByUserId = receivedByUserId
            });

            membership.StartDate = paymentDate;
            membership.ExpiryDate = paymentDate.AddMonths(planDuration.Value);
            membership.MembershipStatus = "Active";
            membership.UpdatedAt = paymentDate;

            if (membership.ReservedParkingSpotId.HasValue)
            {
                var ownedSpot = await dbContext.ParkingSpots
                    .FirstOrDefaultAsync(
                        spot => spot.ParkingSpotId == membership.ReservedParkingSpotId.Value,
                        cancellationToken);

                if (ownedSpot is null ||
                    ownedSpot.SpotType != 3 ||
                    ownedSpot.DeletedAt != null)
                {
                    return PaymentCreationResult.Failure(
                        "The owned parking slot assigned to this membership is no longer available.");
                }

                ownedSpot.SpotStatus = "Reserved";
                ownedSpot.IsAvailableForUse = true;
                ownedSpot.UpdatedAt = paymentDate;
            }
        }
        else
        {
            return PaymentCreationResult.Failure("Choose a supported payment type.");
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return PaymentCreationResult.Success(receiptId);
    }
}

public sealed record PaymentCreationResult(bool Succeeded, string? Message, string? ReceiptId)
{
    public static PaymentCreationResult Failure(string message) => new(false, message, null);
    public static PaymentCreationResult Success(string receiptId) => new(true, null, receiptId);
}
