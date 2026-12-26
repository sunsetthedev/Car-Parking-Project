using System.ComponentModel.DataAnnotations;
using SmartPark.Models.Business;

namespace SmartPark.ViewModels;

public sealed class CustomerLoginViewModel
{
    [Required, EmailAddress, StringLength(100)]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Keep me signed in")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}

public sealed class CustomerRegistrationViewModel
{
    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(100)]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [Required, Phone, StringLength(20)]
    [Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }

    [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "Use at least one uppercase letter, one lowercase letter, and one number.")]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class CustomerVehicleViewModel
{
    [Required, StringLength(20)]
    [Display(Name = "License plate")]
    public string PlateNumber { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Vehicle type")]
    public string? VehicleType { get; set; }

    [StringLength(50)]
    public string? Brand { get; set; }

    [StringLength(50)]
    public string? Model { get; set; }

    [StringLength(30)]
    public string? Color { get; set; }
}

public sealed class CustomerPortalViewModel
{
    public IReadOnlyList<Vehicle> Vehicles { get; init; } = [];
    public IReadOnlyList<MembershipViewModel> Memberships { get; init; } = [];
}
