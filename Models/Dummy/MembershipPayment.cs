namespace SmartPark.Models.Business;

public class MembershipPayment
{
    public int MembershipPaymentId { get; set; }
    public string ReceiptId { get; set; } = string.Empty;
    public int ParkingMembershipId { get; set; }
    public int PaymentMethodId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string? TransactionReference { get; set; }
    public string ReceivedByUserId { get; set; } = string.Empty;
}
