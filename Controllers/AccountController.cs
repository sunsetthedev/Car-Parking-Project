using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmartPark.Models;
using SmartPark.Services;
using SmartPark.ViewModels;

namespace SmartPark.Controllers;

public class AccountController(
    SignInManager<User> signInManager,
    UserManager<User> userManager,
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
        return RedirectToAction(nameof(Login));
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
