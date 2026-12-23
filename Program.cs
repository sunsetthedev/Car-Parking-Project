
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartPark.Data;
using SmartPark.Models;
using SmartPark.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. MVC Services
builder.Services.AddControllersWithViews();

// 2. Database Connection
var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection is missing.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// 3. Identity Registration
builder.Services
    .AddIdentity<User, Role>(options =>
    {
        // Password Settings
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;

        // User Settings
        options.User.RequireUniqueEmail = true;

        // Lockout Settings
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// 4. Email Settings
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));

builder.Services.AddScoped<EmailService>();

// 5. Security Log Service
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<SecurityLogService>();

// 6. Cookie Settings
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(1);
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// 7. Build Application
var app = builder.Build();


// TEMPORARY DATABASE CHECK
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<ApplicationDbContext>();

    var connection = db.Database.GetDbConnection();

    await connection.OpenAsync();

    using var command = connection.CreateCommand();

    command.CommandText = @"
        SELECT
            @@SERVERNAME AS ServerName,
            DB_NAME() AS DatabaseName,
            OBJECT_ID('dbo.SecurityLogs', 'U') AS SecurityLogsObjectId;
    ";

    using var reader = await command.ExecuteReaderAsync();

    if (await reader.ReadAsync())
    {
        Console.WriteLine("SERVER: " + reader["ServerName"]);
        Console.WriteLine("DATABASE: " + reader["DatabaseName"]);
        Console.WriteLine("SECURITY LOGS ID: " +
            reader["SecurityLogsObjectId"]);
    }

    await connection.CloseAsync();
}


// 8. Database Initialization
if (app.Configuration.GetValue<bool>("Database:AutoCreate"))
{
    var masterConnection = app.Configuration
        .GetConnectionString("MasterConnection")
        ?? throw new InvalidOperationException(
            "MasterConnection is missing.");

    await DatabaseInitializer.InitializeAsync(
        masterConnection,
        app.Environment.ContentRootPath);
}

// 9. Middleware Configuration
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

// Authentication must come before Authorization
app.UseAuthentication();

app.UseAuthorization();

// 10. Default Route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
