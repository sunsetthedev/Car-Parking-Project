using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data;
using SmartPark.Data.Business;
using SmartPark.Models;
using SmartPark.Services;
using SmartPark.ViewModels;

namespace SmartPark.Controllers;

public class AccountController(
    SignInManager<User> signInManager,
    UserManager<User> userManager,
    RoleManager<Role> roleManager,
    ApplicationDbContext dbContext,
    SecurityLogService securityLogService) : Controller
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction(nameof(Login));

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToLocal(returnUrl);

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.FindByNameAsync(model.UserName);
        if (user is null || !user.IsActive || user.DeletedAt is not null)
        {
            await securityLogService.LogAsync(
                "Login Failed",
                "Login failed: account not found or inactive.",
                user?.Id,
                model.UserName);
            ModelState.AddModelError(
                string.Empty,
                "The username or password is incorrect, or the account is inactive.");
            return View(model);
        }

        var userRoles = await userManager.GetRolesAsync(user);
        if (!userRoles.Any(role =>
                role is "Admin" or "Staff" or "Cashier"))
        {
            await securityLogService.LogAsync(
                "Login Failed",
                "Staff login attempted with a non-staff account.",
                user.Id,
                user.UserName);
            ModelState.AddModelError(string.Empty, "The username or password is incorrect, or the account is inactive.");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            await securityLogService.LogAsync(
                "Login Success",
                "User logged in successfully.",
                user.Id,
                user.UserName);
            return RedirectToLocal(model.ReturnUrl);
        }

        if (result.IsLockedOut)
        {
            await securityLogService.LogAsync(
                "Account Locked",
                "Account temporarily locked after failed login attempts.",
                user.Id,
                user.UserName);
            ModelState.AddModelError(
                string.Empty,
                "This account is temporarily locked. Contact your administrator.");
        }
        else
        {
            await securityLogService.LogAsync(
                "Login Failed",
                "Incorrect password.",
                user.Id,
                user.UserName);
            ModelState.AddModelError(
                string.Empty,
                "The username or password is incorrect, or the account is inactive.");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is not null)
        {
            await securityLogService.LogAsync(
                "Logout",
                "User logged out.",
                user.Id,
                user.UserName);
        }

        await signInManager.SignOutAsync();
        return RedirectToAction(
            user is not null && await userManager.IsInRoleAsync(user, "Customer")
                ? nameof(CustomerLogin)
                : nameof(Login));
    }

    [HttpGet]
    public IActionResult CustomerLogin(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToLocal(returnUrl);

        return View(new CustomerLoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CustomerLogin(CustomerLoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null || !user.IsActive || user.DeletedAt is not null
            || !await userManager.IsInRoleAsync(user, "Customer"))
        {
            await securityLogService.LogAsync(
                "Customer Login Failed",
                "Customer login failed: account not found, inactive, or not a customer.",
                user?.Id,
                user?.UserName ?? model.Email);
            ModelState.AddModelError(string.Empty, "The email or password is incorrect, or the account is inactive.");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            await securityLogService.LogAsync(
                "Customer Login Success",
                "Customer signed in successfully.",
                user.Id,
                user.UserName);
            return RedirectToLocal(model.ReturnUrl);
        }

        if (result.IsLockedOut)
            ModelState.AddModelError(string.Empty, "This account is temporarily locked. Try again later.");
        else
            ModelState.AddModelError(string.Empty, "The email or password is incorrect, or the account is inactive.");

        await securityLogService.LogAsync(
            result.IsLockedOut ? "Customer Account Locked" : "Customer Login Failed",
            result.IsLockedOut
                ? "Customer account temporarily locked after failed login attempts."
                : "Customer entered an incorrect password.",
            user.Id,
            user.UserName);

        return View(model);
    }

    [HttpGet]
    public IActionResult RegisterCustomer()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(HomeController.Index), "Home");

        return View(new CustomerRegistrationViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterCustomer(CustomerRegistrationViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var customerRole = await roleManager.FindByNameAsync("Customer");
        if (customerRole is null || !customerRole.IsActive || customerRole.DeletedAt is not null)
            throw new InvalidOperationException("The Customer role is unavailable. Contact the system administrator.");

        var email = model.Email.Trim();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);
        var user = new User
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber)
                ? null
                : model.PhoneNumber.Trim(),
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        var roleResult = await userManager.AddToRoleAsync(user, "Customer");
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync();
            foreach (var error in roleResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        var customerId = await dbContext.Database.SqlQuery<int>($"""
            SELECT TOP (1)
                CASE WHEN DeletedAt IS NULL THEN CustomerId ELSE -CustomerId END AS [Value]
            FROM dbo.Customers
            WHERE Email = {email}
            ORDER BY CustomerId
            """).SingleOrDefaultAsync();

        if (customerId < 0)
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "A customer record with this email has been archived. Please contact SmartPark staff.");
            return View(model);
        }

        if (customerId > 0)
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.Customers
                SET CustomerName = {user.FullName},
                    PhoneNumber = {user.PhoneNumber},
                    UpdatedAt = SYSUTCDATETIME()
                WHERE CustomerId = {customerId}
                """);
        }
        else
        {
            var memberNumber = $"TMP-{Guid.NewGuid():N}"[..30];
            await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO dbo.Customers
                    (MemberNumber, CustomerName, PhoneNumber, Email)
                VALUES ({memberNumber}, {user.FullName}, {user.PhoneNumber}, {email})
                """);

            customerId = await dbContext.Database.SqlQuery<int>($"""
                SELECT CustomerId AS [Value]
                FROM dbo.Customers
                WHERE MemberNumber = {memberNumber}
                """).SingleAsync();

            await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.Customers
                SET MemberNumber = {$"SPK-{DateTime.UtcNow:yyyy}-{customerId:D6}"}
                WHERE CustomerId = {customerId}
                """);
        }

        await transaction.CommitAsync();
        await signInManager.SignInAsync(user, isPersistent: false);
        await securityLogService.LogAsync(
            "Customer Registered",
            "Customer created an account.",
            user.Id,
            user.UserName);

        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = await GetActiveUserAsync();
        if (user is null)
            return RedirectToAction(nameof(Login));

        return View(user);
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> EditProfile()
    {
        var user = await GetActiveUserAsync();
        if (user is null)
            return RedirectToAction(nameof(Login));

        return View(new EditProfileViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber
        });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProfile(EditProfileViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await GetActiveUserAsync();
        if (user is null)
            return RedirectToAction(nameof(Login));

        var isCustomer = await userManager.IsInRoleAsync(user, "Customer");
        if (isCustomer &&
            (string.IsNullOrWhiteSpace(model.PhoneNumber) ||
             model.PhoneNumber.Length > 20 ||
             model.Email.Trim().Length > 100))
        {
            if (string.IsNullOrWhiteSpace(model.PhoneNumber))
                ModelState.AddModelError(nameof(model.PhoneNumber), "Phone number is required for a customer account.");
            else if (model.PhoneNumber.Length > 20)
                ModelState.AddModelError(nameof(model.PhoneNumber), "Phone number cannot exceed 20 characters.");

            if (model.Email.Trim().Length > 100)
                ModelState.AddModelError(nameof(model.Email), "Email address cannot exceed 100 characters.");

            return View(model);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        var existingEmail = user.Email;
        user.FullName = model.FullName.Trim();
        user.Email = model.Email.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber)
            ? null
            : model.PhoneNumber.Trim();

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        if (isCustomer && !string.IsNullOrWhiteSpace(existingEmail))
        {
            await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.Customers
                SET CustomerName = {user.FullName},
                    Email = {user.Email},
                    PhoneNumber = {user.PhoneNumber},
                    UpdatedAt = SYSUTCDATETIME()
                WHERE Email = {existingEmail}
                  AND DeletedAt IS NULL
                """);
        }

        await transaction.CommitAsync();
        await signInManager.RefreshSignInAsync(user);
        await securityLogService.LogAsync(
            "Profile Updated",
            "User updated profile information.",
            user.Id,
            user.UserName);
        TempData["Success"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword() => View();

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await GetActiveUserAsync();
        if (user is null)
            return RedirectToAction(nameof(Login));

        var result = await userManager.ChangePasswordAsync(
            user,
            model.CurrentPassword,
            model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        await securityLogService.LogAsync(
            "Password Changed",
            "User changed password successfully.",
            user.Id,
            user.UserName);
        TempData["Success"] = "Password changed successfully.";
        return RedirectToAction(nameof(ChangePassword));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private async Task<User?> GetActiveUserAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is not null && user.IsActive && user.DeletedAt is null)
            return user;

        await signInManager.SignOutAsync();
        return null;
    }

    private IActionResult RedirectToLocal(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(HomeController.Index), "Home");
}
