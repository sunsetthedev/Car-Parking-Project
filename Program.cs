using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Car_Parking_Project.Interfaces;
using Car_Parking_Project.Services;
using SmartPark.Data;
using SmartPark.Data.Business;
using SmartPark.Models;
using SmartPark.Services;
using SmartPark.Services.Business;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("SmartPark")
    ?? throw new InvalidOperationException("ConnectionStrings:SmartPark is missing.");

builder.Services.AddControllersWithViews();
builder.Services.AddAuthorization(options =>
{
    foreach (var permission in PermissionCatalog.All)
    {
        options.AddPolicy(permission.Name, policy =>
            policy.RequireAuthenticatedUser()
                .RequireClaim(PermissionCatalog.Type, permission.Name));
    }
});
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDbContext<SmartParkBusinessDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<User, Role>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromSeconds(30));
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Events.OnRedirectToLogin = context =>
    {
        var customerRoute = context.Request.Path.StartsWithSegments("/CustomerPortal");
        var loginPath = customerRoute
            ? "/Account/CustomerLogin"
            : options.LoginPath.ToString();
        var returnUrl = context.Request.Path + context.Request.QueryString;
        context.Response.Redirect(
            $"{loginPath}?ReturnUrl={Uri.EscapeDataString(returnUrl)}");
        return Task.CompletedTask;
    };
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<InitialAdminSeeder>();
builder.Services.AddScoped<InitialCashierSeeder>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<SecurityLogService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IDriverService, DriverService>();
builder.Services.AddScoped<IVehicleService, VehicleService>();
builder.Services.AddScoped<IParkingSessionService, Car_Parking_Project.Services.ParkingSessionService>();
builder.Services.AddScoped<IParkingSpotAssignmentService, ParkingSpotAssignmentService>();
builder.Services.AddScoped<TicketNumberService>();
builder.Services.AddScoped<IParkingFloorService, ParkingFloorService>();
builder.Services.AddScoped<IParkingZoneService, ParkingZoneService>();
builder.Services.AddScoped<IParkingSpotService, ParkingSlotService>();
builder.Services.AddScoped<IParkingRateService, ParkingRateService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<ParkingLayoutService>();
builder.Services.AddScoped<MembershipExpiryService>();
builder.Services.AddHostedService<MembershipExpiryHostedService>();

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:AutoCreate"))
{
    await DatabaseInitializer.InitializeAsync(
        app.Configuration.GetConnectionString("MasterConnection")
            ?? throw new InvalidOperationException("MasterConnection is missing."),
        app.Environment.ContentRootPath);
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
    var customerRole = await roleManager.FindByNameAsync("Customer");
    if (customerRole is null)
    {
        customerRole = new Role { Name = "Customer", IsActive = true };
        var roleResult = await roleManager.CreateAsync(customerRole);
        if (!roleResult.Succeeded)
        {
            var errors = string.Join("; ", roleResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Could not create the Customer role: {errors}");
        }
    }
    else if (!customerRole.IsActive || customerRole.DeletedAt is not null)
    {
        throw new InvalidOperationException("The Customer role exists but is inactive or deleted.");
    }

    foreach (var roleName in new[] { "Admin", "Staff", "Cashier", "Customer" })
    {
        var role = await roleManager.FindByNameAsync(roleName);
        if (role is null)
        {
            role = new Role { Name = roleName, IsActive = true };
            var createResult = await roleManager.CreateAsync(role);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"Could not create the {roleName} role: {errors}");
            }
        }

        var existingClaims = await roleManager.GetClaimsAsync(role);
        var existingPermissions = existingClaims
            .Where(claim => claim.Type == PermissionCatalog.Type)
            .Select(claim => claim.Value)
            .ToHashSet(StringComparer.Ordinal);

        if (!roleName.Equals("Customer", StringComparison.Ordinal))
        {
            var desiredPermissions = PermissionCatalog.ForRole(roleName);
            foreach (var permission in desiredPermissions)
            {
                if (!existingPermissions.Contains(permission))
                {
                    await roleManager.AddClaimAsync(
                        role,
                        new System.Security.Claims.Claim(PermissionCatalog.Type, permission));
                }
            }
        }
    }

    await scope.ServiceProvider
        .GetRequiredService<InitialAdminSeeder>()
        .SeedAsync();
    await scope.ServiceProvider
        .GetRequiredService<InitialCashierSeeder>()
        .SeedAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
