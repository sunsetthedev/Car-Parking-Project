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
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<EmailLog> EmailLogs => Set<EmailLog>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<SecurityLog> SecurityLogs => Set<SecurityLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("dbo");

        builder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.Property(user => user.Id).HasMaxLength(450);
            entity.Property(user => user.FullName).HasMaxLength(100).IsRequired();
            entity.Property(user => user.UserName).HasMaxLength(256).IsRequired();
            entity.Property(user => user.NormalizedUserName).HasMaxLength(256);
            entity.Property(user => user.Email).HasMaxLength(256);
            entity.Property(user => user.NormalizedEmail).HasMaxLength(256);
            entity.Property(user => user.PasswordHash).IsRequired();
            entity.Property(user => user.PhoneNumber).HasMaxLength(30);
            entity.Property(user => user.IsActive).HasDefaultValue(true);
            entity.Property(user => user.CreatedAt)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .ValueGeneratedOnAdd();
            entity.Property(user => user.UpdatedAt).HasColumnType("datetime2(0)");
            entity.Property(user => user.DeletedAt).HasColumnType("datetime2(0)");
            entity.HasIndex(user => user.UserName)
                .IsUnique()
                .HasDatabaseName("UX_Users_UserName");
            entity.HasIndex(user => user.NormalizedUserName)
                .IsUnique()
                .HasFilter("[NormalizedUserName] IS NOT NULL")
                .HasDatabaseName("UX_Users_NormalizedUserName");
            entity.HasIndex(user => user.NormalizedEmail)
                .HasDatabaseName("IX_Users_NormalizedEmail");
        });

        builder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.Property(role => role.Id).HasMaxLength(450);
            entity.Property(role => role.Name).HasMaxLength(256).IsRequired();
            entity.Property(role => role.NormalizedName).HasMaxLength(256).IsRequired();
            entity.Property(role => role.IsActive).HasDefaultValue(true);
            entity.Property(role => role.CreatedAt)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .ValueGeneratedOnAdd();
            entity.Property(role => role.UpdatedAt).HasColumnType("datetime2(0)");
            entity.Property(role => role.DeletedAt).HasColumnType("datetime2(0)");
            entity.HasIndex(role => role.NormalizedName)
                .IsUnique()
                .HasDatabaseName("UX_Roles_NormalizedName");
        });

        builder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRoles");
            entity.HasKey(userRole => new { userRole.UserId, userRole.RoleId });
            entity.Property(userRole => userRole.CreatedAt)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");
        });

        builder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins");
        builder.Entity<RoleClaim>().ToTable("RoleClaims");
        builder.Entity<IdentityUserToken<string>>().ToTable("UserTokens");

        builder.Entity<EmailLog>(entity =>
        {
            entity.ToTable("EmailLogs");
            entity.HasKey(emailLog => emailLog.EmailLogId);
            entity.Property(emailLog => emailLog.EmailType).HasMaxLength(50).IsRequired();
            entity.Property(emailLog => emailLog.RecipientEmail).HasMaxLength(256).IsRequired();
            entity.Property(emailLog => emailLog.Subject).HasMaxLength(200).IsRequired();
            entity.Property(emailLog => emailLog.EmailStatus).HasMaxLength(20).IsRequired();
            entity.Property(emailLog => emailLog.ErrorMessage).HasMaxLength(1000);
            entity.Property(emailLog => emailLog.CreatedAt)
                .HasColumnType("datetime2(0)")
                .HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(emailLog => emailLog.SentAt).HasColumnType("datetime2(0)");
        });

        builder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(notification => notification.NotificationId);
            entity.Property(notification => notification.UserId).HasMaxLength(450).IsRequired();
            entity.Property(notification => notification.Title).HasMaxLength(100).IsRequired();
            entity.Property(notification => notification.Message).HasMaxLength(500).IsRequired();
            entity.Property(notification => notification.IsRead).HasDefaultValue(false);
            entity.Property(notification => notification.CreatedAt).HasColumnType("datetime2(0)");
            entity.Property(notification => notification.UpdatedAt).HasColumnType("datetime2(0)");
            entity.Property(notification => notification.ReadAt).HasColumnType("datetime2(0)");
            entity.Property(notification => notification.DeletedAt).HasColumnType("datetime2(0)");
        });

        builder.Entity<SecurityLog>(entity =>
        {
            entity.ToTable("SecurityLogs");
            entity.HasKey(securityLog => securityLog.SecurityLogId);
            entity.Property(securityLog => securityLog.UserName).HasMaxLength(100);
            entity.Property(securityLog => securityLog.Action).HasMaxLength(50).IsRequired();
            entity.Property(securityLog => securityLog.Description).HasMaxLength(500);
        });
    }
}
