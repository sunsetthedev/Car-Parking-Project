using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Car_Parking_Project.ViewModels;

public class SpotTransferViewModel
{
    public int ParkingSessionId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string PlateNumber { get; set; } = string.Empty;
    public string? CurrentSpotNumber { get; set; }

    [Required]
    [Display(Name = "New parking spot")]
    public int? NewParkingSpotId { get; set; }

    [StringLength(200)]
    public string? Reason { get; set; }

    public IEnumerable<SelectListItem> AvailableSpots { get; set; } = Enumerable.Empty<SelectListItem>();
}
