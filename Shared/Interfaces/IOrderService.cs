using System.Collections.Generic;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;

namespace GIBS.Module.Shop.Services
{
    public interface IOrderService
    {
        Task<List<Order>> GetOrdersAsync(int moduleId);
        Task<Order> GetOrderAsync(int orderId, int moduleId);
        Task<List<OrderItem>> GetOrderItemsAsync(int orderId, int moduleId);
        Task<Order> UpdateOrderStatusAsync(int orderId, int moduleId, string status);
    }
}
