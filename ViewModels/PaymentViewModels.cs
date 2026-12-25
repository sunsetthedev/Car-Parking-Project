using System.ComponentModel.DataAnnotations;

namespace SmartPark.ViewModels;

public sealed class PaymentListViewModel(IReadOnlyList<PaymentRecordViewModel> payments)
{
    public IReadOnlyList<PaymentRecordViewModel> Payments { get; } = payments;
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
}

public sealed class SelectPaymentMethodViewModel
{
    public int PaymentMethodId { get; set; }
    public string MethodName { get; set; } = string.Empty;
}
