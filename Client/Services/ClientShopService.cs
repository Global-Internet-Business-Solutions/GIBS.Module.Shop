using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Oqtane.Services;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Services
{

    public class ClientShopService : ServiceBase, IShopService
    {
        public ClientShopService(HttpClient http, SiteState siteState) : base(http, siteState) { }

        private string Apiurl => CreateApiUrl("Shop");

        public async Task<List<Models.Shop>> GetShopsAsync(int ModuleId)
        {
            List<Models.Shop> Shops = await GetJsonAsync<List<Models.Shop>>(CreateAuthorizationPolicyUrl($"{Apiurl}?moduleid={ModuleId}", EntityNames.Module, ModuleId), Enumerable.Empty<Models.Shop>().ToList());
            return Shops.OrderBy(item => item.Name).ToList();
        }

        public async Task<Models.Shop> GetShopAsync(int ShopId, int ModuleId)
        {
            return await GetJsonAsync<Models.Shop>(CreateAuthorizationPolicyUrl($"{Apiurl}/{ShopId}/{ModuleId}", EntityNames.Module, ModuleId));
        }

        public async Task<Models.Shop> AddShopAsync(Models.Shop Shop)
        {
            return await PostJsonAsync<Models.Shop>(CreateAuthorizationPolicyUrl($"{Apiurl}", EntityNames.Module, Shop.ModuleId), Shop);
        }

        public async Task<Models.Shop> UpdateShopAsync(Models.Shop Shop)
        {
            return await PutJsonAsync<Models.Shop>(CreateAuthorizationPolicyUrl($"{Apiurl}/{Shop.ShopId}", EntityNames.Module, Shop.ModuleId), Shop);
        }

        public async Task DeleteShopAsync(int ShopId, int ModuleId)
        {
            await DeleteAsync(CreateAuthorizationPolicyUrl($"{Apiurl}/{ShopId}/{ModuleId}", EntityNames.Module, ModuleId));
        }
    }
}
