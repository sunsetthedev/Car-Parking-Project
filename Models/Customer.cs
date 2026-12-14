using System.ComponentModel.DataAnnotations;

namespace Car_Parking_Project.Models;

public class Customer
{
    public int CustomerId { get; set; }

    [Required, StringLength(30)]
    public string MemberNumber { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? NRCNumber { get; set; }

    [Required, Phone, StringLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(100)]
    public string? Email { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
}
