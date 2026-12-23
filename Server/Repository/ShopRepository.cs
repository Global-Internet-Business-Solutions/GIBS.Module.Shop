using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Collections.Generic;
using Oqtane.Modules;

namespace GIBS.Module.Shop.Repository
{
    public interface IShopRepository
    {
        IEnumerable<Models.Shop> GetShops(int ModuleId);
        Models.Shop GetShop(int ShopId);
        Models.Shop GetShop(int ShopId, bool tracking);
        Models.Shop AddShop(Models.Shop Shop);
        Models.Shop UpdateShop(Models.Shop Shop);
        void DeleteShop(int ShopId);
    }

    public class ShopRepository : IShopRepository, ITransientService
    {
        private readonly IDbContextFactory<ShopContext> _factory;

        public ShopRepository(IDbContextFactory<ShopContext> factory)
        {
            _factory = factory;
        }

        public IEnumerable<Models.Shop> GetShops(int ModuleId)
        {
            using var db = _factory.CreateDbContext();
            return db.Shop
		.Where(item => item.ModuleId == ModuleId)
		.AsNoTracking()
		.ToList();
        }

        public Models.Shop GetShop(int ShopId)
        {
            return GetShop(ShopId, false);
        }

        public Models.Shop GetShop(int ShopId, bool tracking)
        {
            using var db = _factory.CreateDbContext();
            if (tracking)
            {
                return db.Shop
		    .Find(ShopId);
            }
            else
            {
                return db.Shop
		    .AsNoTracking()
		    .FirstOrDefault(item => item.ShopId == ShopId);
            }
        }

        public Models.Shop AddShop(Models.Shop Shop)
        {
            using var db = _factory.CreateDbContext();
            db.Shop.Add(Shop);
            db.SaveChanges();
            return Shop;
        }

        public Models.Shop UpdateShop(Models.Shop Shop)
        {
            using var db = _factory.CreateDbContext();
            db.Entry(Shop).State = EntityState.Modified;
            db.SaveChanges();
            return Shop;
        }

        public void DeleteShop(int ShopId)
        {
            using var db = _factory.CreateDbContext();
            Models.Shop Shop = db.Shop.Find(ShopId);
            db.Shop.Remove(Shop);
            db.SaveChanges();
        }
    }
}
