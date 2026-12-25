using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using Oqtane.Services;
using GIBS.Module.Shop.Services;

namespace GIBS.Module.Shop.Startup
{
    public class ClientStartup : IClientStartup
    {
        public void ConfigureServices(IServiceCollection services)
        {
            if (!services.Any(s => s.ServiceType == typeof(IProductService)))
            {
                services.AddScoped<IProductService, ClientProductService>();
            }
            if (!services.Any(s => s.ServiceType == typeof(IOrderService)))
            {
                services.AddScoped<IOrderService, ClientOrderService>();
            }
        }
    }
}
