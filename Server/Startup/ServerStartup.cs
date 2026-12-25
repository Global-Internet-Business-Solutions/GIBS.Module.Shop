using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Oqtane.Infrastructure;
using GIBS.Module.Shop.Repository;
using GIBS.Module.Shop.Services;

namespace GIBS.Module.Shop.Startup
{
    public class ServerStartup : IServerStartup
    {
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            // not implemented
        }

        public void ConfigureMvc(IMvcBuilder mvcBuilder)
        {
            // not implemented
        }

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddTransient<IProductService, ServerProductService>();
            services.AddTransient<IOrderService, ServerOrderService>();
            services.AddTransient<IOrderRepository, OrderRepository>();
            services.AddDbContextFactory<ShopContext>(opt => { }, ServiceLifetime.Transient);
        }
    }
}
