using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Collections.Generic;
using Oqtane.Modules;

namespace GIBS.Module.Shop.Repository
{
    public interface IProductRepository
    {
        IEnumerable<Models.Product> GetActiveProducts(int moduleId);
        IEnumerable<Models.Product> GetProducts(int ModuleId);
        Models.Product GetProduct(int ProductId);
        Models.Product GetProduct(int ProductId, bool tracking);
        Models.Product AddProduct(Models.Product Product);
        Models.Product UpdateProduct(Models.Product Product);
        void DeleteProduct(int ProductId);
    }

    public class ProductRepository : IProductRepository, ITransientService
    {
        private readonly IDbContextFactory<ShopContext> _factory;

        public ProductRepository(IDbContextFactory<ShopContext> factory)
        {
            _factory = factory;
        }

        public IEnumerable<Models.Product> GetActiveProducts(int moduleId)
        {
            using var db = _factory.CreateDbContext();
            return db.Shop.Where(item => item.ModuleId == moduleId && item.IsActive)
                .AsNoTracking().ToList();
        }

        public IEnumerable<Models.Product> GetProducts(int ModuleId)
        {
            using var db = _factory.CreateDbContext();
            return db.Shop
		.Where(item => item.ModuleId == ModuleId)
		.AsNoTracking()
		.ToList();
        }

        public Models.Product GetProduct(int ProductId)
        {
            return GetProduct(ProductId, false);
        }

        public Models.Product GetProduct(int ProductId, bool tracking)
        {
            using var db = _factory.CreateDbContext();
            if (tracking)
            {
                return db.Shop
		    .Find(ProductId);
            }
            else
            {
				return db.Shop
			.AsNoTracking()
			.FirstOrDefault(item => item.ProductId == ProductId);
			}
		}

        public Models.Product AddProduct(Models.Product Product)
        {
            using var db = _factory.CreateDbContext();
            db.Shop.Add(Product);
            db.SaveChanges();
            return Product;
        }

        public Models.Product UpdateProduct(Models.Product Product)
        {
            using var db = _factory.CreateDbContext();
            db.Entry(Product).State = EntityState.Modified;
            db.SaveChanges();
            return Product;
        }

        public void DeleteProduct(int ProductId)
        {
            using var db = _factory.CreateDbContext();
            Models.Product Product = db.Shop.Find(ProductId);
            db.Shop.Remove(Product);
            db.SaveChanges();
        }
    }
}
