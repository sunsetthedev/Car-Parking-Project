
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Models;
using SmartPark.Services;
using SmartPark.ViewModels;

namespace SmartPark.Controllers;

[Authorize(Policy = PermissionCatalog.UserManage)]
public class UsersController : Controller
{
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<Role> _roleManager;
    private readonly SecurityLogService _securityLogService;

    public UsersController(
        UserManager<User> userManager,
        RoleManager<Role> roleManager,
        SecurityLogService securityLogService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _securityLogService = securityLogService;
    }

    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);

        var query = _userManager.Users.Where(u => u.DeletedAt == null);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.FullName.Contains(term) ||
                (u.UserName != null && u.UserName.Contains(term)) ||
                (u.Email != null && u.Email.Contains(term)));
        }

        var total = await query.CountAsync();
        var users = await query
            .OrderBy(u => u.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = new List<EditUserViewModel>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("Customer", StringComparer.OrdinalIgnoreCase))
                continue;

            items.Add(new EditUserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                UserName = user.UserName ?? "",
                Email = user.Email,
                IsActive = user.IsActive,
                Role = roles.FirstOrDefault() ?? "No Role"
            });
        }

        ViewData["Search"] = search;
        ViewData["PageSize"] = pageSize;
        return View(new PagedResult<EditUserViewModel>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadRolesAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        await LoadRolesAsync();

        if (!ModelState.IsValid)
            return View(model);

        if (!await IsValidRoleAsync(model.Role))
        {
            ModelState.AddModelError(
                nameof(model.Role),
                "Invalid role. Please select an active role.");

            return View(model);
        }

        var user = new User
        {
            FullName = model.FullName,
            UserName = model.UserName,
            Email = model.Email,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(
            user, model.Password);

        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        var roleResult = await _userManager.AddToRoleAsync(
            user, model.Role);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            foreach (var error in roleResult.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        await _securityLogService.LogAsync(
            action: "User Created",
            description: $"Created user: {user.UserName}, Role: {model.Role}",
            userId: _userManager.GetUserId(User),
            userName: User.Identity?.Name
        );

        TempData["Success"] = "User created successfully.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user == null || user.DeletedAt != null)
            return NotFound();

        var roles = await _userManager.GetRolesAsync(user);

        await LoadRolesAsync();

        return View(new EditUserViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            UserName = user.UserName ?? "",
            Email = user.Email,
            IsActive = user.IsActive,
            Role = roles.FirstOrDefault() ?? ""
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EditUserViewModel model)
    {
        await LoadRolesAsync();

        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByIdAsync(model.Id);

        if (user == null || user.DeletedAt != null)
            return NotFound();

        if (!await IsValidRoleAsync(model.Role))
        {
            ModelState.AddModelError(
                nameof(model.Role),
                "Invalid role. Please select an active role.");

            return View(model);
        }

        var currentUserId = _userManager.GetUserId(User);

        if (user.Id == currentUserId &&
            user.IsActive &&
            !model.IsActive)
        {
            ModelState.AddModelError(
                nameof(model.IsActive),
                "You cannot deactivate your own account.");

            return View(model);
        }

        var oldFullName = user.FullName;
        var oldEmail = user.Email;
        var oldUserName = user.UserName;
        var oldIsActive = user.IsActive;
        var oldEmailConfirmed = user.EmailConfirmed;

        var oldRoles = (await _userManager.GetRolesAsync(user)).ToList();
        var oldRole = oldRoles.FirstOrDefault() ?? "No Role";

        var currentlyAdmin = await _userManager.IsInRoleAsync(
            user, "Admin");

        if (currentlyAdmin &&
            (model.Role != "Admin" || !model.IsActive))
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");

            var activeAdmins = admins.Count(a =>
                a.IsActive && a.DeletedAt == null);

            if (activeAdmins <= 1)
            {
                ModelState.AddModelError(
                    nameof(model.Role),
                    "Cannot change or deactivate the last active Admin.");

                return View(model);
            }
        }

        if (oldRoles.Any())
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(
                user, oldRoles);

            if (!removeResult.Succeeded)
            {
                foreach (var error in removeResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }
        }

        var addResult = await _userManager.AddToRoleAsync(
            user, model.Role);

        if (!addResult.Succeeded)
        {
            if (oldRoles.Any())
                await _userManager.AddToRolesAsync(user, oldRoles);

            foreach (var error in addResult.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        user.FullName = model.FullName.Trim();
        user.UserName = model.UserName.Trim();
        user.Email = model.Email?.Trim();
        user.IsActive = model.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        bool emailChanged = !string.Equals(
            oldEmail?.Trim(),
            user.Email?.Trim(),
            StringComparison.OrdinalIgnoreCase);

        if (emailChanged)
            user.EmailConfirmed = false;

        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            await _userManager.RemoveFromRoleAsync(user, model.Role);

            if (oldRoles.Any())
                await _userManager.AddToRolesAsync(user, oldRoles);

            user.FullName = oldFullName;
            user.UserName = oldUserName;
            user.Email = oldEmail;
            user.EmailConfirmed = oldEmailConfirmed;
            user.IsActive = oldIsActive;

            foreach (var error in updateResult.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        if (oldIsActive && !user.IsActive)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        await _securityLogService.LogAsync(
            action: "User Updated",
            description:
                $"Updated user: {user.UserName}. " +
                $"Name: {oldFullName} -> {user.FullName}; " +
                $"Email: {oldEmail} -> {user.Email}; " +
                $"Role: {oldRole} -> {model.Role}; " +
                $"Active: {oldIsActive} -> {user.IsActive}",
            userId: currentUserId,
            userName: User.Identity?.Name
        );

        TempData["Success"] = "User updated successfully.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user == null || user.DeletedAt != null)
            return NotFound();

        var roles = await _userManager.GetRolesAsync(user);

        return View(new EditUserViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            UserName = user.UserName ?? "",
            Email = user.Email,
            IsActive = user.IsActive,
            Role = roles.FirstOrDefault() ?? "No Role"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user == null || user.DeletedAt != null)
            return NotFound();

        var currentUserId = _userManager.GetUserId(User);

        if (user.Id == currentUserId && user.IsActive)
        {
            TempData["Error"] =
                "You cannot deactivate your own account.";

            return RedirectToAction(nameof(Index));
        }

        if (user.IsActive &&
            await _userManager.IsInRoleAsync(user, "Admin"))
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");

            var activeAdmins = admins.Count(a =>
                a.IsActive && a.DeletedAt == null);

            if (activeAdmins <= 1)
            {
                TempData["Error"] =
                    "You cannot deactivate the last active Admin.";

                return RedirectToAction(nameof(Index));
            }
        }

        var oldStatus = user.IsActive;

        user.IsActive = !user.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);

        if (result.Succeeded)
        {
            if (!user.IsActive)
            {
                await _userManager.UpdateSecurityStampAsync(user);
            }

            await _securityLogService.LogAsync(
                action: user.IsActive
                    ? "User Activated"
                    : "User Deactivated",
                description:
                    $"User: {user.UserName}. " +
                    $"Status: {oldStatus} -> {user.IsActive}",
                userId: currentUserId,
                userName: User.Identity?.Name
            );

            TempData["Success"] = user.IsActive
                ? "User activated successfully."
                : "User deactivated successfully.";
        }
        else
        {
            TempData["Error"] = string.Join(
                " ",
                result.Errors.Select(e => e.Description));
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null || user.DeletedAt != null)
            return NotFound();

        var currentUserId = _userManager.GetUserId(User);
        if (user.Id == currentUserId)
        {
            TempData["Error"] = "You cannot delete your own account.";
            return RedirectToAction(nameof(Index));
        }

        if (await _userManager.IsInRoleAsync(user, "Admin"))
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            var activeAdmins = admins.Count(admin =>
                admin.Id != user.Id &&
                admin.IsActive &&
                admin.DeletedAt == null);
            if (activeAdmins == 0)
            {
                TempData["Error"] = "You cannot delete the last active Admin.";
                return RedirectToAction(nameof(Index));
            }
        }

        user.IsActive = false;
        user.DeletedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        var result = await _userManager.UpdateAsync(user);
        if (result.Succeeded)
        {
            await _userManager.UpdateSecurityStampAsync(user);
            await _securityLogService.LogAsync(
                action: "User Deleted",
                description: $"Soft-deleted user: {user.UserName}",
                userId: currentUserId,
                userName: User.Identity?.Name
            );
            TempData["Success"] = "User deleted successfully.";
        }
        else
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(error => error.Description));
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadRolesAsync()
    {
        ViewBag.Roles = await _roleManager.Roles
            .Where(r => r.IsActive &&
                        r.DeletedAt == null &&
                        r.Name != "Customer")
            .OrderBy(r => r.Name)
            .Select(r => r.Name!)
            .ToListAsync();
    }

    private async Task<bool> IsValidRoleAsync(string? roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
            return false;

        return await _roleManager.Roles
            .AnyAsync(r =>
                r.Name == roleName &&
                r.IsActive &&
                r.DeletedAt == null);
    }
}
