using Car_Parking_Project.ViewModels;

namespace Car_Parking_Project.Interfaces;

public interface IParkingSpotAssignmentService
{
    Task<ParkingSpotOptionViewModel?> AssignAvailableSpotAsync(byte membershipType, int? reservedParkingSpotId, bool isWalkIn);
    Task<IReadOnlyList<ParkingSpotOptionViewModel>> GetAvailableSpotsAsync(byte membershipType, int? reservedParkingSpotId, bool isWalkIn);
    Task<bool> OccupySpecificSpotAsync(int parkingSpotId);
    Task ReleaseSpotAsync(int parkingSpotId, int? reservedParkingSpotId);
}
