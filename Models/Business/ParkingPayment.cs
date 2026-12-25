namespace SmartPark.Models.Business;

public class ParkingPayment
{
    public int ParkingPaymentId { get; set; }
    public string ReceiptId { get; set; } = string.Empty;
    public int ParkingSessionId { get; set; }
    public int PaymentMethodId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public string? TransactionReference { get; set; }
    public string ReceivedByUserId { get; set; } = string.Empty;
}
