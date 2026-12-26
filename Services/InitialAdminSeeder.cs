using Microsoft.AspNetCore.Identity;
using SmartPark.Data;
using SmartPark.Models;

namespace SmartPark.Services;

public sealed class InitialAdminSeeder(
    IConfiguration configuration,
    ApplicationDbContext dbContext,
    RoleManager<Role> roleManager,
    UserManager<User> userManager,
    ILogger<InitialAdminSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var userName = configuration["BootstrapAdmin:UserName"];
        var password = configuration["BootstrapAdmin:Password"];
        var email = configuration["BootstrapAdmin:Email"];

        if (string.IsNullOrWhiteSpace(userName)
            && string.IsNullOrWhiteSpace(password)
            && string.IsNullOrWhiteSpace(email))
            return;

        if (string.IsNullOrWhiteSpace(userName)
            || string.IsNullOrWhiteSpace(password)
            || string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException(
                "BootstrapAdmin:UserName, BootstrapAdmin:Password, and BootstrapAdmin:Email must all be configured.");
        }

        if (userName.Length > 256)
            throw new InvalidOperationException("BootstrapAdmin:UserName cannot exceed 256 characters.");

        email = email.Trim();
        if (email.Length > 256)
            throw new InvalidOperationException("BootstrapAdmin:Email cannot exceed 256 characters.");

        var fullName = configuration["BootstrapAdmin:FullName"];
        if (string.IsNullOrWhiteSpace(fullName))
            fullName = userName;
        if (fullName.Length > 100)
            throw new InvalidOperationException("BootstrapAdmin:FullName cannot exceed 100 characters.");

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var adminRole = await roleManager.FindByNameAsync("Admin");
        if (adminRole is null)
        {
            adminRole = new Role { Name = "Admin", IsActive = true };
            var roleResult = await roleManager.CreateAsync(adminRole);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join("; ", roleResult.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Could not create the Admin role: {errors}");
            }
        }
        else if (!adminRole.IsActive)
        {
            throw new InvalidOperationException("The Admin role exists but is inactive.");
        }

        var existingUser = await userManager.FindByNameAsync(userName);
        if (existingUser is not null)
        {
            var isAdmin = await userManager.IsInRoleAsync(existingUser, "Admin");
            if (!existingUser.IsActive || existingUser.DeletedAt is not null || !isAdmin)
            {
                throw new InvalidOperationException(
                    "The configured bootstrap username already belongs to an inactive or non-Admin account.");
            }

            if (string.IsNullOrWhiteSpace(existingUser.Email))
            {
                existingUser.Email = email;
                var updateResult = await userManager.UpdateAsync(existingUser);
                if (!updateResult.Succeeded)
                {
                    var errors = string.Join("; ", updateResult.Errors.Select(error => error.Description));
                    throw new InvalidOperationException($"Could not set the bootstrap Admin email: {errors}");
                }
            }
            else if (!string.Equals(existingUser.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "The configured bootstrap Admin already has a different email address.");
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
            throw new InvalidOperationException($"Could not create the bootstrap Admin account: {errors}");
        }

        var membershipResult = await userManager.AddToRoleAsync(user, "Admin");
        if (!membershipResult.Succeeded)
        {
            var errors = string.Join("; ", membershipResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Could not assign the Admin role: {errors}");
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Created the configured bootstrap Admin account.");
    }
}
