using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Oqtane.Modules;
using Oqtane.Repository;
using Oqtane.Infrastructure;
using Oqtane.Repository.Databases.Interfaces;

namespace GIBS.Module.Shop.Repository
{
    public class ShopContext : DBContextBase, ITransientService, IMultiDatabase
    {
        public virtual DbSet<Models.Product> Shop { get; set; }
        public virtual DbSet<Models.CartItem> CartItems { get; set; }
        public virtual DbSet<Models.Order> Orders { get; set; }
        public virtual DbSet<Models.OrderItem> OrderItems { get; set; }
        public virtual DbSet<Models.StripeEvent> StripeEvents { get; set; }
        public virtual DbSet<Oqtane.Models.Notification> Notifications { get; set; }

        public ShopContext(IDBContextDependencies DBContextDependencies) : base(DBContextDependencies)
        {
            // ContextBase handles multi-tenant database connections
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Models.Product>().ToTable(ActiveDatabase.RewriteName("GIBSShop_Product"));
            builder.Entity<Models.Product>().Property(x => x.Price).HasPrecision(18, 2);
            builder.Entity<Models.Product>().HasIndex(x => new { x.ModuleId, x.IsActive });

            builder.Entity<Models.CartItem>().ToTable(ActiveDatabase.RewriteName("GIBSShop_CartItem"), table =>
                table.HasCheckConstraint(ActiveDatabase.RewriteName("CK_GIBSShop_CartItem_Quantity"),
                    $"{ActiveDatabase.DelimitName(ActiveDatabase.RewriteName("Quantity"))} > 0"));
            builder.Entity<Models.CartItem>().HasIndex(x => new { x.ModuleId, x.CartToken });
            builder.Entity<Models.CartItem>().HasOne<Models.Product>().WithMany()
                .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Models.Order>().ToTable(ActiveDatabase.RewriteName("GIBSShop_Order"));
            builder.Entity<Models.Order>().Property(x => x.SubTotal).HasPrecision(18, 2);
            builder.Entity<Models.Order>().Property(x => x.TaxAmount).HasPrecision(18, 2);
            builder.Entity<Models.Order>().Property(x => x.ShippingAmount).HasPrecision(18, 2);
            builder.Entity<Models.Order>().Property(x => x.TotalAmount).HasPrecision(18, 2);
            builder.Entity<Models.Order>().HasIndex(x => new { x.ModuleId, x.OrderNumber }).IsUnique();
            builder.Entity<Models.Order>().HasIndex(x => x.StripeSessionId);

            builder.Entity<Models.StripeEvent>().ToTable(ActiveDatabase.RewriteName("GIBSShop_StripeEvent"));
            builder.Entity<Models.StripeEvent>().HasIndex(x => new { x.ModuleId, x.EventId }).IsUnique();

            builder.Entity<Oqtane.Models.Notification>().ToTable(ActiveDatabase.RewriteName("Notification"), table => table.ExcludeFromMigrations());

            builder.Entity<Models.OrderItem>().ToTable(ActiveDatabase.RewriteName("GIBSShop_OrderItem"), table =>
                table.HasCheckConstraint(ActiveDatabase.RewriteName("CK_GIBSShop_OrderItem_Quantity"),
                    $"{ActiveDatabase.DelimitName(ActiveDatabase.RewriteName("Quantity"))} > 0"));
            builder.Entity<Models.OrderItem>().Property(x => x.UnitPrice).HasPrecision(18, 2);
            builder.Entity<Models.OrderItem>().Property(x => x.LineTotal).HasPrecision(18, 2);
            builder.Entity<Models.OrderItem>().HasOne<Models.Order>().WithMany()
                .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
