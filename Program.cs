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
    options.ValidationInterval = TimeSpan.FromMinutes(1));
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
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
