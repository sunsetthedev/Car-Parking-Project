using Car_Parking_Project.ViewModels;

namespace Car_Parking_Project.Interfaces;

public interface IParkingSpotAssignmentService
{
    Task<ParkingSpotOptionViewModel?> AssignAvailableSpotAsync(byte membershipType, int? reservedParkingSpotId, bool isWalkIn);
    Task<IReadOnlyList<ParkingSpotOptionViewModel>> GetAvailableSpotsAsync(byte membershipType, int? reservedParkingSpotId, bool isWalkIn);
    Task<IReadOnlyList<ParkingSpotAvailabilityViewModel>> GetSpotAvailabilityAsync(
        byte membershipType,
        int? reservedParkingSpotId,
        bool isWalkIn);
    Task<bool> OccupySpecificSpotAsync(int parkingSpotId, bool allowReserved = false);
    Task ReleaseSpotAsync(int parkingSpotId, int? reservedParkingSpotId);
}
