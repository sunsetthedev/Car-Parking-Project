using SmartPark.Data;
using SmartPark.Data.Business;
using SmartPark.Models;
using SmartPark.Services;
using SmartPark.Services.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("SmartPark")
        ?? throw new InvalidOperationException("ConnectionStrings:SmartPark is missing.")));
builder.Services.AddDbContext<SmartParkBusinessDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("SmartPark")
        ?? throw new InvalidOperationException("ConnectionStrings:SmartPark is missing.")));
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<InitialCashierSeeder>();
builder.Services.AddIdentity<User, Role>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();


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
            ?? throw new InvalidOperationException("MasterConnection is missing."),
        app.Environment.ContentRootPath);
}

await using (var scope = app.Services.CreateAsyncScope())
{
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
