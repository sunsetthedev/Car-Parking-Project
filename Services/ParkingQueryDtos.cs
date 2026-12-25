namespace Car_Parking_Project.Services;

public sealed class MembershipSnapshot
{
    public int ParkingMembershipId { get; set; }
    public byte MembershipType { get; set; }
    public int? ReservedParkingSpotId { get; set; }
    public int AgreedFreeMinutes { get; set; }
    public decimal AgreedDiscountPercent { get; set; }
}

public sealed class ParkingRateSnapshot
{
    public int ParkingRateId { get; set; }
    public decimal HourlyRate { get; set; }
    public decimal LostTicketFee { get; set; }
}

public sealed class TransferPolicySnapshot
{
    public byte MembershipType { get; set; }
    public int? ReservedParkingSpotId { get; set; }
    public bool IsWalkIn { get; set; }
}
