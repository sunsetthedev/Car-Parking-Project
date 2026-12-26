using Microsoft.AspNetCore.Identity;
using SmartPark.Data;
using SmartPark.Models;

namespace SmartPark.Services;

public sealed class InitialCashierSeeder(
    IConfiguration configuration,
    ApplicationDbContext dbContext,
    RoleManager<Role> roleManager,
    UserManager<User> userManager,
    ILogger<InitialCashierSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var userName = configuration["BootstrapCashier:UserName"];
        var password = configuration["BootstrapCashier:Password"];
        var email = configuration["BootstrapCashier:Email"];

        if (string.IsNullOrWhiteSpace(userName)
            && string.IsNullOrWhiteSpace(password)
            && string.IsNullOrWhiteSpace(email))
            return;

        if (string.IsNullOrWhiteSpace(userName)
            || string.IsNullOrWhiteSpace(password)
            || string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException(
                "BootstrapCashier:UserName, BootstrapCashier:Password, and BootstrapCashier:Email must all be configured.");
        }

        if (userName.Length > 256)
            throw new InvalidOperationException("BootstrapCashier:UserName cannot exceed 256 characters.");

        email = email.Trim();
        if (email.Length > 256)
            throw new InvalidOperationException("BootstrapCashier:Email cannot exceed 256 characters.");

        var fullName = configuration["BootstrapCashier:FullName"];
        if (string.IsNullOrWhiteSpace(fullName))
            fullName = userName;
        if (fullName.Length > 100)
            throw new InvalidOperationException("BootstrapCashier:FullName cannot exceed 100 characters.");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var cashierRole = await roleManager.FindByNameAsync("Cashier");
        if (cashierRole is null)
        {
            cashierRole = new Role { Name = "Cashier", IsActive = true };
            var roleResult = await roleManager.CreateAsync(cashierRole);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join("; ", roleResult.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Could not create the Cashier role: {errors}");
            }
        }

        var existingUser = await userManager.FindByNameAsync(userName);
        if (existingUser is not null)
        {
            var isCashier = await userManager.IsInRoleAsync(existingUser, "Cashier");
            if (!existingUser.IsActive || existingUser.DeletedAt is not null || !isCashier)
            {
                throw new InvalidOperationException(
                    "The configured bootstrap username already belongs to an inactive or non-Cashier account.");
            }

            if (string.IsNullOrWhiteSpace(existingUser.Email))
            {
                existingUser.Email = email;
                var updateResult = await userManager.UpdateAsync(existingUser);
                if (!updateResult.Succeeded)
                {
                    var errors = string.Join("; ", updateResult.Errors.Select(error => error.Description));
                    throw new InvalidOperationException($"Could not set the bootstrap Cashier email: {errors}");
                }
            }
            else if (!string.Equals(existingUser.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "The configured bootstrap Cashier already has a different email address.");
            }

            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var user = new User
        {
            UserName = userName,
            Email = email,
            FullName = fullName,
            IsActive = true
        };
        var userResult = await userManager.CreateAsync(user, password);
        if (!userResult.Succeeded)
        {
            var errors = string.Join("; ", userResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Could not create the bootstrap Cashier account: {errors}");
        }

        var membershipResult = await userManager.AddToRoleAsync(user, "Cashier");
        if (!membershipResult.Succeeded)
        {
            var errors = string.Join("; ", membershipResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Could not assign the Cashier role: {errors}");
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Created the configured bootstrap Cashier account.");
    }
}
