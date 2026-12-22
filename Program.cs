using Car_Parking_Project.Data;
using Car_Parking_Project.Interfaces;
using Car_Parking_Project.Models;
using Car_Parking_Project.Services;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using SmartPark.Data;

// ==========================================
// 1. CREATE WEB APPLICATION BUILDER
// ==========================================

var builder = WebApplication.CreateBuilder(args);


// ==========================================
// 2. DATABASE CONNECTION
// ==========================================

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found."
    );

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString)
);


// ==========================================
// 3. ASP.NET CORE IDENTITY
// ==========================================

builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = false;
    })
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();


// ==========================================
// 4. MVC AND RAZOR PAGES
// ==========================================

builder.Services.AddControllersWithViews();

builder.Services.AddRazorPages();


// ==========================================
// 5. MEMBER 2 - CUSTOMER SERVICES
// ==========================================

builder.Services.AddScoped<ICustomerService, CustomerService>();


// ==========================================
// 6. MEMBER 2 - VEHICLE SERVICES
// ==========================================

builder.Services.AddScoped<IVehicleService, VehicleService>();


// ==========================================
// 7. MEMBER 2 - DRIVER SERVICES
// ==========================================

builder.Services.AddScoped<IDriverService, DriverService>();


// ==========================================
// 8. MEMBER 2 - PARKING SERVICES
// ==========================================

builder.Services.AddScoped<
    IParkingSpotAssignmentService,
    ParkingSpotAssignmentService
>();

builder.Services.AddScoped<
    IParkingSessionService,
    ParkingSessionService
>();

builder.Services.AddSingleton<TicketNumberService>();


// ==========================================
// 9. BUILD APPLICATION
// ==========================================

var app = builder.Build();


// ==========================================
// 10. DATABASE AUTO INITIALIZATION
// ==========================================

// Create SmartParkDB if AutoCreate is enabled.
// Requires a valid MasterConnection in configuration.

if (app.Configuration.GetValue<bool>("Database:AutoCreate"))
{
    var masterConnection = builder.Configuration
        .GetConnectionString("MasterConnection")
        ?? throw new InvalidOperationException(
            "Connection string 'MasterConnection' not found."
        );

    await DatabaseInitializer.InitializeAsync(
        masterConnection,
        app.Environment.ContentRootPath
    );
}


// ==========================================
// 11. ERROR HANDLING
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}


// ==========================================
// 12. HTTP MIDDLEWARE
// ==========================================

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();


// ==========================================
// 13. AUTHENTICATION AND AUTHORIZATION
// ==========================================

app.UseAuthentication();

app.UseAuthorization();


// ==========================================
// 14. MVC ROUTING
// ==========================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);


// ==========================================
// 15. IDENTITY RAZOR PAGES
// ==========================================

app.MapRazorPages();


// ==========================================
// 16. RUN APPLICATION
// ==========================================

app.Run();