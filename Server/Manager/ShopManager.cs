using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Oqtane.Modules;
using Oqtane.Models;
using Oqtane.Infrastructure;
using Oqtane.Interfaces;
using Oqtane.Enums;
using Oqtane.Repository;
using GIBS.Module.Shop.Repository;
using System.Threading.Tasks;

namespace GIBS.Module.Shop.Manager
{
    public class ShopManager : MigratableModuleBase, IInstallable, IPortable, ISearchable
    {
        private readonly IProductRepository _productRepository;
        private readonly IDBContextDependencies _DBContextDependencies;

        public ShopManager(IProductRepository productRepository, IDBContextDependencies DBContextDependencies)
        {
            _productRepository = productRepository;
            _DBContextDependencies = DBContextDependencies;
        }

        public bool Install(Tenant tenant, string version)
        {
            return Migrate(new ShopContext(_DBContextDependencies), tenant, MigrationType.Up);
        }

        public bool Uninstall(Tenant tenant)
        {
            return Migrate(new ShopContext(_DBContextDependencies), tenant, MigrationType.Down);
        }

        public string ExportModule(Oqtane.Models.Module module)
        {
            string content = "";
            List<Models.Product> Products = _productRepository.GetProducts(module.ModuleId).ToList();
            if (Products != null)
            {
                content = JsonSerializer.Serialize(Products);
            }
            return content;
        }

        public void ImportModule(Oqtane.Models.Module module, string content, string version)
        {
            List<Models.Product> Products = null;
            if (!string.IsNullOrEmpty(content))
            {
                Products = JsonSerializer.Deserialize<List<Models.Product>>(content);
            }
            if (Products != null)
            {
                foreach(var Product in Products)
                {
                    _productRepository.AddProduct(new Models.Product
                    {
                        ModuleId = module.ModuleId,
                        Sku = Product.Sku,
                        Name = Product.Name,
                        ShortDescription = Product.ShortDescription,
                        Description = Product.Description,
                        Price = Product.Price,
                        ImageUrl = Product.ImageUrl,
                        WeightOunces = Product.WeightOunces,
                        Inventory = Product.Inventory,
                        IsActive = Product.IsActive,
                        SortOrder = Product.SortOrder
                    });
                }
            }
        }

        public Task<List<SearchContent>> GetSearchContentsAsync(PageModule pageModule, DateTime lastIndexedOn)
        {
           var searchContentList = new List<SearchContent>();

           foreach (var Product in _productRepository.GetProducts(pageModule.ModuleId))
           {
               if (Product.ModifiedOn >= lastIndexedOn)
               {
                   searchContentList.Add(new SearchContent
                   {
                       EntityName = "GIBSShop_Product",
                       EntityId = Product.ProductId.ToString(),
                       Title = Product.Name,
                       Body = Product.Name,
                       ContentModifiedBy = Product.ModifiedBy,
                       ContentModifiedOn = Product.ModifiedOn
                   });
               }
           }

           return Task.FromResult(searchContentList);
        }
    }
}
