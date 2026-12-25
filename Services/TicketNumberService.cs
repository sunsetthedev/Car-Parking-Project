namespace Car_Parking_Project.Services;

public class TicketNumberService
{
    public string CreateTicketNumber()
    {
        // The unique database index remains the final protection against duplicates.
        return $"SPK-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..27].ToUpperInvariant();
    }
}
