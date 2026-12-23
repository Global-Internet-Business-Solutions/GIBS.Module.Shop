using System.Collections.Generic;
using System.Threading.Tasks;

namespace GIBS.Module.Shop.Services
{
    public interface IShopService 
    {
        Task<List<Models.Shop>> GetShopsAsync(int ModuleId);

        Task<Models.Shop> GetShopAsync(int ShopId, int ModuleId);

        Task<Models.Shop> AddShopAsync(Models.Shop Shop);

        Task<Models.Shop> UpdateShopAsync(Models.Shop Shop);

        Task DeleteShopAsync(int ShopId, int ModuleId);
    }
}
