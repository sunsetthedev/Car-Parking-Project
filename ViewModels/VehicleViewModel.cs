
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Car_Parking_Project.ViewModels;

public class VehicleViewModel
{
    public int VehicleId { get; set; }

    public int? CustomerId { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Plate number")]
    public string PlateNumber { get; set; } = string.Empty;

    [StringLength(30)]
    public string? VehicleType { get; set; }

    [StringLength(50)]
    public string? Brand { get; set; }

    [StringLength(50)]
    public string? Model { get; set; }

    [StringLength(30)]
    public string? Color { get; set; }

    public string? CustomerName { get; set; }

    public IEnumerable<SelectListItem> Customers { get; set; } = [];
}
