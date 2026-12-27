using System.Threading.Tasks;
using GIBS.Module.Shop.Models;

namespace GIBS.Module.Shop.Services
{
    public interface IShopCredentialsService
    {
        Task UpdateCredentialsAsync(int moduleId, ShopCredentials credentials);
    }
}
