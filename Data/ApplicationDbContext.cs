using Car_Parking_Project.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Car_Parking_Project.Data;

/// <summary>
/// Shared EF Core context. Identity is mapped to the dbo.Users/Roles/UserRoles
/// table names in the SmartPark final SQL schema, not the default AspNet* names.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, string>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<VehicleDriver> VehicleDrivers => Set<VehicleDriver>();
    public DbSet<ParkingSession> ParkingSessions => Set<ParkingSession>();
    public DbSet<ParkingSpotHistory> ParkingSpotHistories => Set<ParkingSpotHistory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ASP.NET Core Identity table mapping to the installed SmartParkDB schema.
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.ToTable("Users");
            entity.Property(x => x.FullName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.UserName).HasMaxLength(256).IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(30);
            entity.Property(x => x.PasswordHash).IsRequired();
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<ApplicationRole>(entity =>
        {
            entity.ToTable("Roles");
            entity.Property(x => x.Name).HasMaxLength(256).IsRequired();
            entity.Property(x => x.NormalizedName).HasMaxLength(256).IsRequired();
            entity.Property(x => x.IsActive).HasDefaultValue(true);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims");
        builder.Entity<IdentityUserToken<string>>().ToTable("UserTokens");

        builder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers");
            entity.HasKey(x => x.CustomerId);
            entity.Property(x => x.MemberNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.CustomerName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.NRCNumber).HasMaxLength(50);
            entity.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(100);
            entity.Property(x => x.Address).HasMaxLength(300);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => x.MemberNumber).IsUnique();
            entity.HasIndex(x => x.PhoneNumber);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<Vehicle>(entity =>
        {
            entity.ToTable("Vehicles");
            entity.HasKey(x => x.VehicleId);
            entity.Property(x => x.PlateNumber).HasMaxLength(20).IsRequired();
            entity.Property(x => x.VehicleType).HasMaxLength(30);
            entity.Property(x => x.Brand).HasMaxLength(50);
            entity.Property(x => x.Model).HasMaxLength(50);
            entity.Property(x => x.Color).HasMaxLength(30);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => x.PlateNumber).IsUnique();
            entity.HasIndex(x => x.CustomerId);
            entity.HasOne(x => x.Customer).WithMany(x => x.Vehicles)
                .HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<Driver>(entity =>
        {
            entity.ToTable("Drivers");
            entity.HasKey(x => x.DriverId);
            entity.Property(x => x.DriverName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.NRCNumber).HasMaxLength(50);
            entity.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(100);
            entity.Property(x => x.LicenseNumber).HasMaxLength(50).IsRequired();
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => x.LicenseNumber).IsUnique();
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<VehicleDriver>(entity =>
        {
            entity.ToTable("VehicleDrivers");
            entity.HasKey(x => x.VehicleDriverId);
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => new { x.VehicleId, x.DriverId }).IsUnique();
            entity.HasIndex(x => x.DriverId);
            entity.HasIndex(x => x.VehicleId).IsUnique().HasFilter("[IsPrimary] = 1 AND [DeletedAt] IS NULL");
            entity.HasOne(x => x.Vehicle).WithMany(x => x.VehicleDrivers)
                .HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Driver).WithMany(x => x.VehicleDrivers)
                .HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
            entity.HasQueryFilter(x => x.DeletedAt == null);
        });

        builder.Entity<ParkingSession>(entity =>
        {
            entity.ToTable("ParkingSessions");
            entity.HasKey(x => x.ParkingSessionId);
            entity.Property(x => x.TicketNumber).HasMaxLength(50).IsRequired();
            entity.Property(x => x.EntryCheckerUserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.CashierUserId).HasMaxLength(450);
            entity.Property(x => x.LostTicketApprovedByUserId).HasMaxLength(450);
            entity.Property(x => x.AppliedHourlyRate).HasColumnType("decimal(18,2)");
            entity.Property(x => x.AppliedDiscountPercent).HasColumnType("decimal(5,2)");
            entity.Property(x => x.ParkingFee).HasColumnType("decimal(18,2)");
            entity.Property(x => x.AppliedLostTicketFee).HasColumnType("decimal(18,2)");
            entity.Property(x => x.SessionStatus).HasMaxLength(20).IsRequired();
            entity.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => x.TicketNumber).IsUnique();
            entity.HasIndex(x => new { x.VehicleId, x.EntryTime });
            entity.HasIndex(x => x.DriverId);
            entity.HasIndex(x => new { x.ParkingSpotId, x.ExitTime });
            entity.HasOne(x => x.Vehicle).WithMany(x => x.ParkingSessions)
                .HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Driver).WithMany()
                .HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ParkingSpotHistory>(entity =>
        {
            entity.ToTable("ParkingSpotHistories");
            entity.HasKey(x => x.ParkingSpotHistoryId);
            entity.Property(x => x.Reason).HasMaxLength(200);
            entity.Property(x => x.ChangedAt).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.HasIndex(x => new { x.ParkingSessionId, x.ChangedAt });
            entity.HasOne(x => x.ParkingSession).WithMany()
                .HasForeignKey(x => x.ParkingSessionId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
