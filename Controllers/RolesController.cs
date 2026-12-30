
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Models;
using SmartPark.Services;
using SmartPark.ViewModels;

namespace SmartPark.Controllers;

[Authorize(Policy = PermissionCatalog.RoleManage)]
public class RolesController : Controller
{
    private readonly RoleManager<Role> _roleManager;
    private readonly UserManager<User> _userManager;
    private readonly SecurityLogService _securityLogService;

    public RolesController(
        RoleManager<Role> roleManager,
        UserManager<User> userManager,
        SecurityLogService securityLogService)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _securityLogService = securityLogService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var roles = await _roleManager.Roles
            .Where(r => r.DeletedAt == null)
            .OrderBy(r => r.Name)
            .Select(r => new RoleViewModel
            {
                Id = r.Id,
                Name = r.Name!,
                IsActive = r.IsActive
            })
            .ToListAsync();

        return View(roles);
    }

    [HttpGet]
    public IActionResult Create()
    {
        var model = new RoleViewModel
        {
            AvailablePermissions = PermissionCatalog.All.ToList()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.AvailablePermissions = PermissionCatalog.All.ToList();
            return View(model);
        }

        var roleName = model.Name.Trim();

        if (await _roleManager.RoleExistsAsync(roleName))
        {
            ModelState.AddModelError(
                nameof(model.Name),
                "This role already exists.");

            return View(model);
        }

        var role = new Role
        {
            Name = roleName,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _roleManager.CreateAsync(role);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        await ReplaceRolePermissionsAsync(role, model.SelectedPermissions);

        await _securityLogService.LogAsync(
            action: "Role Created",
            description: $"Created role: {roleName}",
            userId: _userManager.GetUserId(User),
            userName: User.Identity?.Name
        );

        TempData["Success"] = "Role created successfully.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);

        if (role == null || role.DeletedAt != null)
            return NotFound();

        return View(new RoleViewModel
        {
            Id = role.Id,
            Name = role.Name!,
            IsActive = role.IsActive,
            IsSystemRole = role.Name is "Admin" or "Staff" or "Cashier" or "Customer",
            AvailablePermissions = PermissionCatalog.All.ToList(),
            SelectedPermissions = (await _roleManager.GetClaimsAsync(role))
                .Where(claim => claim.Type == PermissionCatalog.Type)
                .Select(claim => claim.Value)
                .ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(RoleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.AvailablePermissions = PermissionCatalog.All.ToList();
            return View(model);
        }

        var role = await _roleManager.FindByIdAsync(model.Id);

        if (role == null || role.DeletedAt != null)
            return NotFound();

        var oldName = role.Name;
        var oldStatus = role.IsActive;
        var newName = model.Name.Trim();

        if (role.Name is "Admin" or "Staff" or "Cashier" or "Customer")
        {
            if (newName != role.Name || !model.IsActive)
            {
                ModelState.AddModelError(
                    "",
                    "Built-in system roles cannot be renamed or deactivated.");

                return View(model);
            }
        }

        var existingRole =
            await _roleManager.FindByNameAsync(newName);

        if (existingRole != null && existingRole.Id != role.Id)
        {
            ModelState.AddModelError(
                nameof(model.Name),
                "This role name already exists.");

            return View(model);
        }

        role.Name = newName;
        role.IsActive = model.IsActive;
        role.UpdatedAt = DateTime.UtcNow;

        var result = await _roleManager.UpdateAsync(role);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        await ReplaceRolePermissionsAsync(role, model.SelectedPermissions);

        await _securityLogService.LogAsync(
            action: "Role Updated",
            description:
                $"Role changed: {oldName} -> {newName}; " +
                $"Active: {oldStatus} -> {role.IsActive}; " +
                $"Permissions: {(model.SelectedPermissions.Any() ? string.Join(", ", model.SelectedPermissions) : "none")}",
            userId: _userManager.GetUserId(User),
            userName: User.Identity?.Name
        );

        TempData["Success"] = "Role updated successfully.";

        return RedirectToAction(nameof(Index));
    }

    private async Task ReplaceRolePermissionsAsync(Role role, IEnumerable<string> permissions)
    {
        var selectedPermissions = role.Name is "Admin" or "Staff" or "Cashier"
            ? PermissionCatalog.ForRole(role.Name!).ToList()
            : (permissions ?? [])
            .Where(permission =>
                PermissionCatalog.All.Any(option => option.Name == permission)
                && PermissionCatalog.CanAssignOperationalPermission(role.Name!, permission))
            .Distinct()
            .ToList();

        var existingClaims = await _roleManager.GetClaimsAsync(role);
        foreach (var claim in existingClaims.Where(claim => claim.Type == PermissionCatalog.Type))
        {
            await _roleManager.RemoveClaimAsync(role, claim);
        }

        foreach (var permission in selectedPermissions)
        {
            await _roleManager.AddClaimAsync(role,
                new System.Security.Claims.Claim(PermissionCatalog.Type, permission));
        }

        var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
        foreach (var assignedUser in usersInRole)
        {
            await _userManager.UpdateSecurityStampAsync(assignedUser);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role == null || role.DeletedAt != null)
            return NotFound();

        if (role.Name is "Admin" or "Staff" or "Cashier" or "Customer")
        {
            TempData["Error"] = "Built-in system roles cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
        if (usersInRole.Any(user => user.IsActive && user.DeletedAt == null))
        {
            TempData["Error"] = "This role is assigned to active users. Reassign or deactivate those users before deleting it.";
            return RedirectToAction(nameof(Index));
        }

        role.IsActive = false;
        role.DeletedAt = DateTime.UtcNow;
        role.UpdatedAt = DateTime.UtcNow;
        var result = await _roleManager.UpdateAsync(role);
        if (result.Succeeded)
        {
            await _securityLogService.LogAsync(
                action: "Role Deleted",
                description: $"Deleted role: {role.Name}",
                userId: _userManager.GetUserId(User),
                userName: User.Identity?.Name
            );
            TempData["Success"] = "Role deleted successfully.";
        }
        else
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(error => error.Description));
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);

        if (role == null || role.DeletedAt != null)
            return NotFound();

        if (role.Name is "Admin" or "Staff" or "Cashier" or "Customer")
        {
            TempData["Error"] =
                "Built-in system roles cannot be deactivated.";

            return RedirectToAction(nameof(Index));
        }

        var usersInRole =
            await _userManager.GetUsersInRoleAsync(role.Name!);

        if (role.IsActive &&
            usersInRole.Any(u =>
                u.IsActive && u.DeletedAt == null))
        {
            TempData["Error"] =
                "This role is assigned to active users. Reassign them before deactivating it.";

            return RedirectToAction(nameof(Index));
        }

        var oldStatus = role.IsActive;

        role.IsActive = !role.IsActive;
        role.UpdatedAt = DateTime.UtcNow;

        var result = await _roleManager.UpdateAsync(role);

        if (result.Succeeded)
        {
            await _securityLogService.LogAsync(
                action: role.IsActive
                    ? "Role Activated"
                    : "Role Deactivated",
                description:
                    $"Role: {role.Name}; " +
                    $"Status: {oldStatus} -> {role.IsActive}",
                userId: _userManager.GetUserId(User),
                userName: User.Identity?.Name
            );

            TempData["Success"] = role.IsActive
                ? "Role activated successfully."
                : "Role deactivated successfully.";
        }
        else
        {
            TempData["Error"] = string.Join(
                " ",
                result.Errors.Select(e => e.Description));
        }

        return RedirectToAction(nameof(Index));
    }
}
