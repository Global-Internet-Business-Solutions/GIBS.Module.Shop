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
        public virtual DbSet<Models.Shop> Shop { get; set; }

        public ShopContext(IDBContextDependencies DBContextDependencies) : base(DBContextDependencies)
        {
            // ContextBase handles multi-tenant database connections
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Models.Shop>().ToTable(ActiveDatabase.RewriteName("GIBSShop"));
        }
    }
}
