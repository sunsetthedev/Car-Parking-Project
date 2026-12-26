using SmartPark.Models.Business;
using Car_Parking_Project.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Car_Parking_Project.Interfaces;

public interface IParkingSessionService
{
    Task<IReadOnlyList<ActiveParkingViewModel>> GetActiveParkingAsync();
    Task<IReadOnlyList<ActiveParkingViewModel>> GetHistoryAsync(string? search = null);
    Task<IReadOnlyList<SelectListItem>> GetAssignedDriversForPlateAsync(string plateNumber);
    Task<MembershipVerificationViewModel> VerifyMembershipForPlateAsync(string plateNumber);
    Task<ParkingSession> EnterAsync(
        string plateNumber,
        int? driverId,
        string entryCheckerUserId,
        int? requestedParkingSpotId = null);
    Task<bool> CalculateFeeAsync(int sessionId);
    Task<VehicleExitViewModel?> FindActiveAsync(string identifier);
    Task<bool> CompleteExitAsync(int sessionId, string cashierUserId);
    Task<ParkingSession?> GetSessionAsync(int id);
    Task<VehicleExitViewModel?> GetTicketAsync(int id);
    Task<SpotTransferViewModel?> GetTransferFormAsync(int sessionId);
    Task<bool> TransferSpotAsync(int sessionId, int newSpotId, string? reason);
    Task<IReadOnlyList<SpotTransferHistoryViewModel>> GetTransferHistoryAsync(int sessionId);
    Task<bool> ReportLostTicketAsync(string identifier);
    Task<bool> ApproveLostTicketAsync(int sessionId, string approvedByUserId);
}
