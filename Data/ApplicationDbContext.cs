using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SmartPark.Models;

namespace SmartPark.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<User, Role, string>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<User>(entity =>
        {
            entity.ToTable("Users", "dbo");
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
            entity.ToTable("Roles", "dbo");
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

        builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles", "dbo");
        builder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims", "dbo");
        builder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins", "dbo");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims", "dbo");
        builder.Entity<IdentityUserToken<string>>().ToTable("UserTokens", "dbo");
    }
}
