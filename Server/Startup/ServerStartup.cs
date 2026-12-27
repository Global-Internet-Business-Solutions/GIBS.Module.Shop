using System;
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
            services.AddTransient<IShopCredentialsService, ServerShopCredentialsService>();
            services.AddTransient<ICheckoutService, ServerCheckoutService>();
            services.AddSingleton<CheckoutRateLimiter>();
            services.AddHttpClient(ServerCheckoutService.ShippoClient, client => client.Timeout = TimeSpan.FromSeconds(30)).RemoveAllLoggers();
            services.AddHttpClient(StripeApi.HttpClientName, client =>
            {
                client.BaseAddress = new Uri("https://api.stripe.com/");
                client.Timeout = TimeSpan.FromSeconds(30);
            }).RemoveAllLoggers();
            services.AddTransient<IStripeApi, StripeApi>();
            services.AddTransient<StripeWebhookProcessor>();
            services.AddTransient<IOrderPaymentRepository, OrderPaymentRepository>();
            services.AddTransient<IOrderRepository, OrderRepository>();
            services.AddDbContextFactory<ShopContext>(opt => { }, ServiceLifetime.Transient);
        }
    }
}
