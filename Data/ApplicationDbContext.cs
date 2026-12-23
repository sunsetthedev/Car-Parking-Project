
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SmartPark.Models;

namespace SmartPark.Data;

public class ApplicationDbContext : IdentityDbContext<
    User,
    Role,
    string,
    IdentityUserClaim<string>,
    UserRole,
    IdentityUserLogin<string>,
    RoleClaim,
    IdentityUserToken<string>>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<EmailLog> EmailLogs { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<SecurityLog> SecurityLogs { get; set; }
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasDefaultSchema("dbo");

        // Users
        builder.Entity<User>(entity =>
        {
            entity.ToTable("Users");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id)
                .HasMaxLength(450);

            entity.Property(x => x.FullName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.UserName)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(x => x.Email)
                .HasMaxLength(256);

            entity.Property(x => x.PhoneNumber)
                .HasMaxLength(30);

            entity.Property(x => x.PasswordHash)
                .IsRequired();

            entity.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.Property(x => x.UpdatedAt)
                .HasColumnType("datetime2(0)");

            entity.Property(x => x.DeletedAt)
                .HasColumnType("datetime2(0)");
        });

        // Roles
        builder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id)
                .HasMaxLength(450);

            entity.Property(x => x.Name)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(x => x.NormalizedName)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.Property(x => x.UpdatedAt)
                .HasColumnType("datetime2(0)");

            entity.Property(x => x.DeletedAt)
                .HasColumnType("datetime2(0)");
        });

        // UserRoles
        builder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRoles");

            entity.HasKey(x => new { x.UserId, x.RoleId });

            entity.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");
        });

        // UserClaims
        builder.Entity<IdentityUserClaim<string>>()
            .ToTable("UserClaims");

        // UserLogins
        builder.Entity<IdentityUserLogin<string>>()
            .ToTable("UserLogins");

        // RoleClaims
        builder.Entity<RoleClaim>()
            .ToTable("RoleClaims");

        // UserTokens
        builder.Entity<IdentityUserToken<string>>()
            .ToTable("UserTokens");


        // EmailLogs
        builder.Entity<EmailLog>(entity =>
        {
            entity.ToTable("EmailLogs");

            entity.HasKey(x => x.EmailLogId);

            entity.Property(x => x.EmailType)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.RecipientEmail)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(x => x.Subject)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.EmailStatus)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.ErrorMessage)
                .HasMaxLength(1000);

            entity.Property(x => x.CreatedAt)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.Property(x => x.SentAt)
                .HasColumnType("datetime2(0)");


            builder.Entity<Notification>(entity =>
            {
                entity.ToTable("Notifications");

                entity.HasKey(x => x.NotificationId);

                entity.Property(x => x.UserId)
                    .HasMaxLength(450);

                entity.Property(x => x.Title)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Message)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.IsRead)
                    .HasDefaultValue(false);

                entity.Property(x => x.CreatedAt)
                    .HasColumnType("datetime2");

                entity.Property(x => x.UpdatedAt)
                    .HasColumnType("datetime2");

                entity.Property(x => x.ReadAt)
                    .HasColumnType("datetime2");

                entity.Property(x => x.DeletedAt)
                    .HasColumnType("datetime2");
            });




        });
    }
}
