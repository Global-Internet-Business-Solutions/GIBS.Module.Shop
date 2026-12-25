using System.Collections.Generic;
using System.Linq;
using GIBS.Module.Shop.Models;
using Microsoft.EntityFrameworkCore;

namespace GIBS.Module.Shop.Repository
{
    public interface IOrderRepository
    {
        List<Order> GetOrders(int moduleId);
        Order GetOrder(int orderId, int moduleId);
        List<OrderItem> GetOrderItems(int orderId, int moduleId);
        Order UpdateStatus(int orderId, int moduleId, string status);
    }

    public class OrderRepository : IOrderRepository
    {
        private readonly IDbContextFactory<ShopContext> _factory;

        public OrderRepository(IDbContextFactory<ShopContext> factory)
        {
            _factory = factory;
        }

        public List<Order> GetOrders(int moduleId)
        {
            using var db = _factory.CreateDbContext();
            return db.Orders.AsNoTracking().Where(order => order.ModuleId == moduleId)
                .OrderByDescending(order => order.OrderId).ToList();
        }

        public Order GetOrder(int orderId, int moduleId)
        {
            using var db = _factory.CreateDbContext();
            return db.Orders.AsNoTracking().FirstOrDefault(order => order.OrderId == orderId && order.ModuleId == moduleId);
        }

        public List<OrderItem> GetOrderItems(int orderId, int moduleId)
        {
            using var db = _factory.CreateDbContext();
            return (from item in db.OrderItems.AsNoTracking()
                    join order in db.Orders.AsNoTracking() on item.OrderId equals order.OrderId
                    where order.OrderId == orderId && order.ModuleId == moduleId
                    orderby item.OrderItemId
                    select item).ToList();
        }

        public Order UpdateStatus(int orderId, int moduleId, string status)
        {
            using var db = _factory.CreateDbContext();
            var order = db.Orders.FirstOrDefault(item => item.OrderId == orderId && item.ModuleId == moduleId);
            if (order != null)
            {
                order.Status = status;
                db.SaveChanges();
            }
            return order;
        }
    }
}
