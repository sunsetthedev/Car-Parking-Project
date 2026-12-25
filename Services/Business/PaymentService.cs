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
            .Where(method => method.IsActive && method.DeletedAt == null)
            .OrderBy(method => method.MethodName)
            .Select(method => new SelectPaymentMethodViewModel
            {
                PaymentMethodId = method.PaymentMethodId,
                MethodName = method.MethodName
            })
            .ToListAsync(cancellationToken);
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
                TransactionReference = payment.TransactionReference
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
                TransactionReference = payment.TransactionReference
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

            var amount = await dbContext.Database
                .SqlQuery<decimal>($"""
                    SELECT TOP (1) AgreedFee AS [Value]
                    FROM dbo.ParkingMemberships
                    WHERE ParkingMembershipId = {request.ParkingMembershipId.Value}
                      AND AgreedFee > 0
                    """)
                .SingleOrDefaultAsync(cancellationToken);

            if (amount <= 0)
                return PaymentCreationResult.Failure(
                    "The membership must exist and have an agreed fee greater than zero.");

            var alreadyPaid = await dbContext.MembershipPayments
                .AnyAsync(
                    payment => payment.ParkingMembershipId == request.ParkingMembershipId.Value,
                    cancellationToken);

            if (alreadyPaid)
                return PaymentCreationResult.Failure("A payment is already recorded for that membership.");

            dbContext.MembershipPayments.Add(new MembershipPayment
            {
                ReceiptId = receiptId,
                ParkingMembershipId = request.ParkingMembershipId.Value,
                PaymentMethodId = request.PaymentMethodId,
                Amount = amount,
                PaymentDate = paymentDate,
                PaymentStatus = "Paid",
                TransactionReference = transactionReference,
                ReceivedByUserId = receivedByUserId
            });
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
