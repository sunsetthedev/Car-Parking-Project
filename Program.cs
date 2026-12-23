using SmartPark.Data;
using SmartPark.Services.Business;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();


// ========================================
// Member 3 - Service Registration
// ========================================

// Member 3 - Service Registration

builder.Services.AddScoped<IParkingFloorService, ParkingFloorService>();

builder.Services.AddScoped<IParkingZoneService, ParkingZoneService>();

builder.Services.AddScoped<IParkingSpotService, ParkingSlotService>();

builder.Services.AddScoped<IParkingRateService, ParkingRateService>();

builder.Services.AddScoped<IMembershipService, MembershipService>();

builder.Services.AddScoped<MembershipExpiryService>();

builder.Services.AddHostedService<MembershipExpiryHostedService>();

var app = builder.Build();

// Create SmartParkDB from the supplied SQL Server script on first run.
// Configure ConnectionStrings:MasterConnection for your SQL Server instance.
if (app.Configuration.GetValue<bool>("Database:AutoCreate"))
{
    await DatabaseInitializer.InitializeAsync(
        app.Configuration.GetConnectionString("MasterConnection")
            ?? throw new InvalidOperationException(
                "MasterConnection is missing."),
        app.Environment.ContentRootPath);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();