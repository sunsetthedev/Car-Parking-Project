using System.ComponentModel.DataAnnotations;

namespace SmartPark.ViewModels;

public sealed class PaymentListViewModel(
    IReadOnlyList<PaymentRecordViewModel> payments,
    IReadOnlyList<PaymentTargetViewModel> pendingMemberships,
    IReadOnlyList<PaymentTargetViewModel> unpaidParkingSessions)
{
    public IReadOnlyList<PaymentRecordViewModel> Payments { get; } = payments;
    public IReadOnlyList<PaymentTargetViewModel> PendingMemberships { get; } = pendingMemberships;
    public IReadOnlyList<PaymentTargetViewModel> UnpaidParkingSessions { get; } = unpaidParkingSessions;
}

public sealed class PaymentRecordViewModel
{
    public string ReceiptId { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public int RelatedRecordId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public string? TransactionReference { get; set; }
    public string ReceivedByUserId { get; set; } = string.Empty;
    public string ReceivedByName { get; set; } = "Unknown cashier";
}

public sealed class IncomeDashboardViewModel
{
    public decimal TodayIncome { get; set; }
    public decimal MonthIncome { get; set; }
    public decimal ParkingIncome { get; set; }
    public decimal MembershipIncome { get; set; }
    public int PaymentCount { get; set; }
    public int ConfirmedHandoffs { get; set; }
    public IReadOnlyList<CashierIncomeViewModel> Cashiers { get; set; } = [];
}

public sealed class CashierIncomeViewModel
{
    public string Name { get; set; } = "Unknown cashier";
    public decimal TodayIncome { get; set; }
    public decimal MonthIncome { get; set; }
    public int PaymentCount { get; set; }
}

public sealed class PaymentCreateViewModel
{
    [Required]
    [RegularExpression("^(Parking|Membership)$", ErrorMessage = "Choose a supported payment type.")]
    public string PaymentType { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Choose an active payment method.")]
    public int PaymentMethodId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Enter a valid parking session ID.")]
    public int? ParkingSessionId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Enter a valid membership ID.")]
    public int? ParkingMembershipId { get; set; }

    [StringLength(100)]
    public string? TransactionReference { get; set; }

    public IReadOnlyList<SelectPaymentMethodViewModel> PaymentMethods { get; set; } = [];

    public IReadOnlyList<PaymentTargetViewModel> ParkingSessions { get; set; } = [];

    public IReadOnlyList<PaymentTargetViewModel> Memberships { get; set; } = [];
}

public sealed class SelectPaymentMethodViewModel
{
    public int PaymentMethodId { get; set; }
    public string MethodName { get; set; } = string.Empty;
}

public sealed class PaymentTargetViewModel
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public sealed class DailyCashHandoffViewModel
{
    public int DailyCashHandoffId { get; set; }
    public DateTime HandoffDate { get; set; }
    public decimal ParkingIncome { get; set; }
    public decimal MembershipIncome { get; set; }
    public decimal TotalIncome { get; set; }
    public string SubmittedByName { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public string Status { get; set; } = "Pending";
}

public sealed class MonthlyCashViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal ParkingIncome { get; set; }
    public decimal MembershipIncome { get; set; }
    public decimal TotalIncome { get; set; }
    public int ConfirmedHandoffs { get; set; }
}
