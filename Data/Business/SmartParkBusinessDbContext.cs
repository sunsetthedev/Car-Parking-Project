using Microsoft.EntityFrameworkCore;
using SmartPark.Models.Business;

namespace SmartPark.Data.Business;

public class SmartParkBusinessDbContext(DbContextOptions<SmartParkBusinessDbContext> options)
    : DbContext(options)
{
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<ParkingPayment> ParkingPayments => Set<ParkingPayment>();
    public DbSet<MembershipPayment> MembershipPayments => Set<MembershipPayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
    }
}
