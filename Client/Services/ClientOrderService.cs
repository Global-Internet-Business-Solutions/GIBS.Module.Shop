using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;
using Oqtane.Services;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Services
{
    public class ClientOrderService : ServiceBase, IOrderService
    {
        public ClientOrderService(HttpClient http, SiteState siteState) : base(http, siteState) { }

        private string ApiUrl => CreateApiUrl("Orders");

        public async Task<List<Order>> GetOrdersAsync(int moduleId)
        {
            return await GetJsonAsync<List<Order>>(CreateAuthorizationPolicyUrl($"{ApiUrl}/{moduleId}", EntityNames.Module, moduleId))
                ?? throw new InvalidOperationException("Order list could not be loaded.");
        }

        public async Task<Order> GetOrderAsync(int orderId, int moduleId)
        {
            return await GetJsonAsync<Order>(CreateAuthorizationPolicyUrl($"{ApiUrl}/{moduleId}/{orderId}", EntityNames.Module, moduleId))
                ?? throw new InvalidOperationException("Order could not be loaded.");
        }

        public async Task<List<OrderItem>> GetOrderItemsAsync(int orderId, int moduleId)
        {
            return await GetJsonAsync<List<OrderItem>>(CreateAuthorizationPolicyUrl($"{ApiUrl}/{moduleId}/{orderId}/items", EntityNames.Module, moduleId))
                ?? throw new InvalidOperationException("Order items could not be loaded.");
        }

        public async Task<Order> UpdateOrderStatusAsync(int orderId, int moduleId, string status)
        {
            return await PutJsonAsync<string, Order>(CreateAuthorizationPolicyUrl($"{ApiUrl}/{moduleId}/{orderId}/status", EntityNames.Module, moduleId), status)
                ?? throw new InvalidOperationException("Order status could not be updated.");
        }
    }
}
