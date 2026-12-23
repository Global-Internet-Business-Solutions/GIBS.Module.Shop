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
        private readonly IShopRepository _ShopRepository;
        private readonly IDBContextDependencies _DBContextDependencies;

        public ShopManager(IShopRepository ShopRepository, IDBContextDependencies DBContextDependencies)
        {
            _ShopRepository = ShopRepository;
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
            List<Models.Shop> Shops = _ShopRepository.GetShops(module.ModuleId).ToList();
            if (Shops != null)
            {
                content = JsonSerializer.Serialize(Shops);
            }
            return content;
        }

        public void ImportModule(Oqtane.Models.Module module, string content, string version)
        {
            List<Models.Shop> Shops = null;
            if (!string.IsNullOrEmpty(content))
            {
                Shops = JsonSerializer.Deserialize<List<Models.Shop>>(content);
            }
            if (Shops != null)
            {
                foreach(var Shop in Shops)
                {
                    _ShopRepository.AddShop(new Models.Shop { ModuleId = module.ModuleId, Name = Shop.Name });
                }
            }
        }

        public Task<List<SearchContent>> GetSearchContentsAsync(PageModule pageModule, DateTime lastIndexedOn)
        {
           var searchContentList = new List<SearchContent>();

           foreach (var Shop in _ShopRepository.GetShops(pageModule.ModuleId))
           {
               if (Shop.ModifiedOn >= lastIndexedOn)
               {
                   searchContentList.Add(new SearchContent
                   {
                       EntityName = "GIBSShop",
                       EntityId = Shop.ShopId.ToString(),
                       Title = Shop.Name,
                       Body = Shop.Name,
                       ContentModifiedBy = Shop.ModifiedBy,
                       ContentModifiedOn = Shop.ModifiedOn
                   });
               }
           }

           return Task.FromResult(searchContentList);
        }
    }
}
