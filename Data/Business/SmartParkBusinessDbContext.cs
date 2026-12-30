using Microsoft.EntityFrameworkCore;
using SmartPark.Models.Business;

namespace SmartPark.Data.Business;

public class SmartParkBusinessDbContext(DbContextOptions<SmartParkBusinessDbContext> options)
    : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<VehicleDriver> VehicleDrivers => Set<VehicleDriver>();
    public DbSet<ParkingSession> ParkingSessions => Set<ParkingSession>();
    public DbSet<ParkingSpotHistory> ParkingSpotHistories => Set<ParkingSpotHistory>();
    public DbSet<ParkingFloor> ParkingFloors => Set<ParkingFloor>();
    public DbSet<ParkingZone> ParkingZones => Set<ParkingZone>();
    public DbSet<ParkingSpot> ParkingSpots => Set<ParkingSpot>();
    public DbSet<ParkingRate> ParkingRates => Set<ParkingRate>();
    public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Membership> ParkingMemberships => Set<Membership>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<ParkingPayment> ParkingPayments => Set<ParkingPayment>();
    public DbSet<MembershipPayment> MembershipPayments => Set<MembershipPayment>();
    public DbSet<DailyCashHandoff> DailyCashHandoffs => Set<DailyCashHandoff>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers", "dbo");
            entity.HasKey(customer => customer.CustomerId);
            entity.HasIndex(customer => customer.MemberNumber).IsUnique();
            entity.Property(customer => customer.MemberNumber).HasMaxLength(30).IsRequired();
            entity.Property(customer => customer.CustomerName).HasMaxLength(100).IsRequired();
            entity.Property(customer => customer.PhoneNumber).HasMaxLength(20).IsRequired();
        });

        modelBuilder.Entity<Driver>(entity =>
        {
            entity.ToTable("Drivers", "dbo");
            entity.HasKey(driver => driver.DriverId);
            entity.HasIndex(driver => driver.LicenseNumber).IsUnique();
        });

        modelBuilder.Entity<Vehicle>(entity =>
        {
            entity.ToTable("Vehicles", "dbo");
            entity.HasKey(vehicle => vehicle.VehicleId);
            entity.HasIndex(vehicle => vehicle.PlateNumber).IsUnique();
            entity.HasOne(vehicle => vehicle.Customer)
                .WithMany(customer => customer.Vehicles)
                .HasForeignKey(vehicle => vehicle.CustomerId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<VehicleDriver>(entity =>
        {
            entity.ToTable("VehicleDrivers", "dbo");
            entity.HasKey(link => link.VehicleDriverId);
            entity.HasIndex(link => new { link.VehicleId, link.DriverId }).IsUnique();
            entity.HasOne(link => link.Vehicle)
                .WithMany(vehicle => vehicle.VehicleDrivers)
                .HasForeignKey(link => link.VehicleId)
                .OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(link => link.Driver)
                .WithMany(driver => driver.VehicleDrivers)
                .HasForeignKey(link => link.DriverId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ParkingFloor>(entity =>
        {
            entity.ToTable("ParkingFloors", "dbo");
            entity.HasKey(floor => floor.ParkingFloorId);
        });

        modelBuilder.Entity<ParkingZone>(entity =>
        {
            entity.ToTable("ParkingZones", "dbo");
            entity.HasKey(zone => zone.ParkingZoneId);
            entity.HasOne(zone => zone.ParkingFloor)
                .WithMany(floor => floor.ParkingZones)
                .HasForeignKey(zone => zone.ParkingFloorId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ParkingSpot>(entity =>
        {
            entity.ToTable("ParkingSpots", "dbo");
            entity.HasKey(spot => spot.ParkingSpotId);
            entity.HasOne(spot => spot.ParkingZone)
                .WithMany(zone => zone.ParkingSpots)
                .HasForeignKey(spot => spot.ParkingZoneId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ParkingRate>(entity =>
        {
            entity.ToTable("ParkingRates", "dbo");
            entity.HasKey(rate => rate.ParkingRateId);
        });

        modelBuilder.Entity<MembershipPlan>(entity =>
        {
            entity.ToTable("MembershipPlans", "dbo");
            entity.HasKey(plan => plan.MembershipPlanId);
        });

        modelBuilder.Entity<Membership>(entity =>
        {
            entity.ToTable("ParkingMemberships", "dbo");
            entity.HasKey(membership => membership.ParkingMembershipId);
        });

        modelBuilder.Entity<ParkingSession>(entity =>
        {
            entity.ToTable("ParkingSessions", "dbo");
            entity.HasKey(session => session.ParkingSessionId);
            entity.HasIndex(session => session.TicketNumber).IsUnique();
            entity.HasOne(session => session.Vehicle)
                .WithMany(vehicle => vehicle.ParkingSessions)
                .HasForeignKey(session => session.VehicleId)
                .OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(session => session.Driver)
                .WithMany()
                .HasForeignKey(session => session.DriverId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<ParkingSpotHistory>(entity =>
        {
            entity.ToTable("ParkingSpotHistories", "dbo");
            entity.HasKey(history => history.ParkingSpotHistoryId);
            entity.HasOne(history => history.ParkingSession)
                .WithMany()
                .HasForeignKey(history => history.ParkingSessionId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<PaymentMethod>(entity =>
        {
            entity.ToTable("PaymentMethods", "dbo");
            entity.HasKey(paymentMethod => paymentMethod.PaymentMethodId);
            entity.Property(paymentMethod => paymentMethod.MethodName).HasMaxLength(50).IsRequired();
            entity.Property(paymentMethod => paymentMethod.CreatedAt).HasColumnType("datetime2(0)");
            entity.Property(paymentMethod => paymentMethod.UpdatedAt).HasColumnType("datetime2(0)");
            entity.Property(paymentMethod => paymentMethod.DeletedAt).HasColumnType("datetime2(0)");
        });

        modelBuilder.Entity<ParkingPayment>(entity =>
        {
            entity.ToTable("ParkingPayments", "dbo");
            entity.HasKey(payment => payment.ParkingPaymentId);
            entity.Property(payment => payment.ReceiptId).HasMaxLength(50).IsRequired();
            entity.Property(payment => payment.Amount).HasColumnType("decimal(18,2)");
            entity.Property(payment => payment.PaymentDate).HasColumnType("datetime2(0)");
            entity.Property(payment => payment.PaymentStatus).HasMaxLength(20).IsRequired();
            entity.Property(payment => payment.TransactionReference).HasMaxLength(100);
            entity.Property(payment => payment.ReceivedByUserId).HasMaxLength(450).IsRequired();
        });

        modelBuilder.Entity<MembershipPayment>(entity =>
        {
            entity.ToTable("MembershipPayments", "dbo");
            entity.HasKey(payment => payment.MembershipPaymentId);
            entity.Property(payment => payment.ReceiptId).HasMaxLength(50).IsRequired();
            entity.Property(payment => payment.Amount).HasColumnType("decimal(18,2)");
            entity.Property(payment => payment.PaymentDate).HasColumnType("datetime2(0)");
            entity.Property(payment => payment.PaymentStatus).HasMaxLength(20).IsRequired();
            entity.Property(payment => payment.TransactionReference).HasMaxLength(100);
            entity.Property(payment => payment.ReceivedByUserId).HasMaxLength(450).IsRequired();
        });

        modelBuilder.Entity<DailyCashHandoff>(entity =>
        {
            entity.ToTable("DailyCashHandoffs", "dbo");
            entity.HasKey(handoff => handoff.DailyCashHandoffId);
            entity.Property(handoff => handoff.ParkingIncome).HasColumnType("decimal(18,2)");
            entity.Property(handoff => handoff.MembershipIncome).HasColumnType("decimal(18,2)");
            entity.Property(handoff => handoff.TotalIncome).HasColumnType("decimal(18,2)");
            entity.HasIndex(handoff => handoff.HandoffDate).IsUnique();
        });
    }
}
