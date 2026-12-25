using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using SmartPark.Models;
using SmartPark.ViewModels;

namespace SmartPark.Controllers;

public sealed class AccountController(
    SignInManager<User> signInManager,
    UserManager<User> userManager) : Controller
{
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToLocal(returnUrl);

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel viewModel)
    {
        if (!ModelState.IsValid)
            return View(viewModel);

        var user = await userManager.FindByNameAsync(viewModel.UserName);
        if (user is null || !user.IsActive || user.DeletedAt is not null)
        {
            ModelState.AddModelError(string.Empty, "The username or password is incorrect, or the account is inactive.");
            return View(viewModel);
        }

        var result = await signInManager.PasswordSignInAsync(
            user,
            viewModel.Password,
            viewModel.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
            return RedirectToLocal(viewModel.ReturnUrl);

        ModelState.AddModelError(
            string.Empty,
            result.IsLockedOut
                ? "This account is temporarily locked. Contact your administrator."
                : "The username or password is incorrect, or the account is inactive.");
        return View(viewModel);
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    private IActionResult RedirectToLocal(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(HomeController.Index), "Home");
}
