using System.ComponentModel.DataAnnotations;

namespace Car_Parking_Project.ViewModels;

public class CustomerRegistrationViewModel
{
    public int CustomerId { get; set; }
    public string? MemberNumber { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Customer name")]
    public string CustomerName { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "NRC number")]
    public string? NRCNumber { get; set; }

    [Required, Phone, StringLength(20)]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(100)]
    public string? Email { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }
}
