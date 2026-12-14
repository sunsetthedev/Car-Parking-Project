namespace Car_Parking_Project.Models;

public class VehicleDriver
{
    public int VehicleDriverId { get; set; }
    public int VehicleId { get; set; }
    public int DriverId { get; set; }
    public bool IsPrimary { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public Vehicle? Vehicle { get; set; }
    public Driver? Driver { get; set; }
}
