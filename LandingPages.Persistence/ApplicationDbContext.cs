using LandingPages.Application.Interfaces;
using LandingPages.Domain.Common.Primitives;
using LandingPages.Domain.Entities;
using LandingPages.Domain.Identities;
using LandingPages.Persistence.Identity;
using LandingPages.Persistence.Repository;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data.Common;

namespace LandingPages.Persistence
{
    public class ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options) :
            IdentityDbContext<User, Role, Guid,
            IdentityUserClaim<Guid>, UserRole, UserLogin,
            IdentityRoleClaim<Guid>, UserToken>(options), IUnitOfWork
    {
        #region Entities
        public DbSet<Landing> Landings => Set<Landing>();
        public DbSet<Lead> Leads => Set<Lead>();
        public DbSet<Campaign> Campaigns => Set<Campaign>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Cookie> Cookies => Set<Cookie>();
        public DbSet<LeadStatusHistory> LeadStatusHistories => Set<LeadStatusHistory>();
        public DbSet<LeadConsent> LeadConsents => Set<LeadConsent>();
        public DbSet<UserCampaign> UserCampaign => Set<UserCampaign>();
        public DbSet<Permission> Permissions => Set<Permission>();
        public DbSet<Module> Modules => Set<Module>();
        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        public DbSet<ProductCampaigns> ProductCampaigns => Set<ProductCampaigns>();
        public DbSet<ManagementLead> ManagementLeads => Set<ManagementLead>();

        #endregion
        // varchar(max) es propio de SQL Server; otros proveedores (SQLite en los tests) usan su tipo por defecto.
        private string? TextColumnType => Database.IsSqlServer() ? "varchar(max)" : null;

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            // SQLite (usado en los tests) no sabe ordenar ni comparar DateTimeOffset: se guarda como número.
            // En SQL Server no cambia nada.
            if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
            {
                configurationBuilder.Properties<DateTimeOffset>()
                    .HaveConversion<Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToBinaryConverter>();
            }
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.HasDefaultSchema("LAN");
            base.OnModelCreating(builder);

            builder.Entity<Landing>()
                .HasOne(l => l.Campaign)
                .WithMany(c => c.Landings)
                .HasForeignKey(l => l.CampaignId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Lead>()
                .HasOne(l => l.Landing)
                .WithMany(lan => lan.Leads)
                .HasForeignKey(l => l.LandingId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Lead>()
                .HasOne(l => l.Campaign)
                .WithMany(c => c.Leads)
                .HasForeignKey(l => l.CampaignId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Lead>()
                .HasOne(l => l.AssignedUser)
                .WithMany()
                .HasForeignKey(l => l.AssignedTo)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Lead>()
                .Property(x => x.AssignedTo)
                .IsRequired(false);

            builder.Entity<ManagementLead>()
                .Property(e => e.StateManagement)
                .HasColumnType(TextColumnType)
                .IsRequired();

            builder.Entity<Lead>()
                .HasOne(l => l.ManagementLead)
                .WithMany(m => m.Leads)
                .HasForeignKey(l => l.ManagementLeadId);

            builder.Entity<LeadConsent>()
                .HasOne(e => e.Lead)
                .WithOne(l => l.LeadConsent)
                .HasForeignKey<LeadConsent>(e => e.LeadId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<LeadStatusHistory>()
                .HasOne(h => h.Lead)
                .WithMany(l => l.LeadStatusHistories)
                .HasForeignKey(h => h.LeadId);

            builder.Entity<LeadStatusHistory>()
                .HasOne(h => h.ManagementLead)
                .WithMany(m => m.LeadStatusHistories)
                .HasForeignKey(h => h.ManagementLeadId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<LeadStatusHistory>()
                .Property(h => h.Description)
                .HasColumnType(TextColumnType)
                .IsRequired(false);

            builder.Entity<UserCampaign>()
                .HasKey(cu => new { cu.CampaignId, cu.UserId });

            builder.Entity<UserCampaign>()
                .HasOne(cu => cu.Campaign)
                .WithMany(c => c.UserCampaigns)
                .HasForeignKey(cu => cu.CampaignId);

            builder.Entity<UserCampaign>()
                .HasOne(cu => cu.User)
                .WithMany(u => u.UserCampaigns)
                .HasForeignKey(cu => cu.UserId);

            builder.Entity<ProductCampaigns>()
                .HasKey(pc => new { pc.ProductId, pc.CampaignId });

            builder.Entity<ProductCampaigns>()
                .HasOne(pc => pc.Product)
                .WithMany(p => p.ProductCampaigns)
                .HasForeignKey(pc => pc.ProductId);

            builder.Entity<ProductCampaigns>()
                .HasOne(pc => pc.Campaign)
                .WithMany(c => c.ProductCampaigns)
                .HasForeignKey(pc => pc.CampaignId);

            IdentityConfiguration.ConfigureIdentity(builder);
        }

        public IRepository<TEntity, TKey> Repository<TEntity, TKey>()
            where TEntity : BaseEntity<TKey>
            where TKey : IEquatable<TKey>
        {
            return new Repository<TEntity, TKey>(this);
        }

        public DbTransaction BeginTransaction()
        {
            var transaction = Database.BeginTransaction();
            return transaction.GetDbTransaction();
        }
    }
}
