
using System.ComponentModel.DataAnnotations;

namespace SmartPark.ViewModels;

public class RoleViewModel
{
    public string Id { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role name is required.")]
    [StringLength(256)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public List<string> SelectedPermissions { get; set; } = [];

    public List<SmartPark.Models.PermissionOption> AvailablePermissions { get; set; } = [];
    public bool IsSystemRole { get; set; }
}
