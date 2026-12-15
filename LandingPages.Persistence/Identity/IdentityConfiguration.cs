using LandingPages.Domain.Identities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LandingPages.Persistence.Identity
{
    public static class IdentityConfiguration
    {
        private const string defSchema = "AUTH";

        public static void ConfigureIdentity(ModelBuilder builder)
        {
            builder.Entity<User>(entity =>
            {
                entity.ToTable("Users", defSchema);
                entity.HasMany(e => e.UserRoles)
                        .WithOne(e => e.User)
                        .HasForeignKey(ur => ur.UserId)
                        .IsRequired();
                entity.HasMany(e => e.Logins)
                        .WithOne(e => e.User)
                        .HasForeignKey(ur => ur.UserId)
                        .IsRequired();
                entity.HasMany(e => e.Tokens)
                        .WithOne(e => e.User)
                        .HasForeignKey(ur => ur.UserId)
                        .IsRequired();
                entity.HasIndex(e => e.Email)
                        .IsUnique();
                entity.HasIndex(e => e.UserName)
                        .IsUnique();
            });

            builder.Entity<Role>(entity =>
            {
                entity.ToTable("Roles", defSchema);
                entity.HasMany(e => e.UserRoles)
                        .WithOne(e => e.Role)
                        .HasForeignKey(ur => ur.RoleId)
                        .IsRequired();
            });

            builder.Entity<UserRole>(entity =>
            {
                entity.ToTable("UserRoles", defSchema);
                entity.HasKey(key => new { key.UserId, key.RoleId });
            });

            builder.Entity<IdentityUserClaim<Guid>>(entity =>
            {
                entity.ToTable("UserClaims", defSchema);
            });

            builder.Entity<UserLogin>(entity =>
            {
                entity.ToTable("UserLogins", defSchema);
                entity.HasKey(key => new { key.ProviderKey, key.LoginProvider });
            });

            builder.Entity<IdentityRoleClaim<Guid>>(entity =>
            {
                entity.ToTable("RoleClaims", defSchema);
            });

            builder.Entity<UserToken>(entity =>
            {
                entity.ToTable("UserTokens", defSchema);
                entity.HasKey(key => new { key.UserId, key.LoginProvider, key.Name });
            });

            builder.Entity<Permission>(entity =>
            {
                entity.ToTable("Permissions", defSchema);
                entity.HasMany(e => e.RolePermissions)
                        .WithOne(e => e.Permission)
                        .HasForeignKey(ur => ur.PermissionId)
                        .IsRequired();
            });

            builder.Entity<Module>(entity =>
            {
                entity.ToTable("Modules", defSchema);
                entity.HasMany(e => e.RolePermissions)
                        .WithOne(e => e.Module)
                        .HasForeignKey(ur => ur.ModuleId)
                        .IsRequired();
            });

            builder.Entity<RolePermission>(entity =>
            {
                entity.ToTable("RolePermissions", defSchema);
                entity.Ignore(e => e.Id);
                entity.HasKey(key => new { key.RoleId, key.ModuleId, key.PermissionId });
                entity.HasOne(e => e.Role)
                    .WithMany(e => e.RolePermissions)
                    .HasForeignKey(e => e.RoleId);
                entity.HasOne(e => e.Permission)
                    .WithMany(e => e.RolePermissions)
                    .HasForeignKey(e => e.PermissionId);
                entity.HasOne(e => e.Module)
                    .WithMany(e => e.RolePermissions)
                    .HasForeignKey(e => e.ModuleId);
            });
        }
    }
}
