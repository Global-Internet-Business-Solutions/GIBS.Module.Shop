using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;
using GIBS.Module.Shop.Repository;
using Microsoft.AspNetCore.Http;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Models;
using Oqtane.Security;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Services
{
    public class ServerOrderService : IOrderService
    {
        private readonly IOrderRepository _orders;
        private readonly IUserPermissions _permissions;
        private readonly IHttpContextAccessor _accessor;
        private readonly ILogManager _logger;
        private readonly Alias _alias;

        public ServerOrderService(IOrderRepository orders, IUserPermissions permissions, IHttpContextAccessor accessor, ITenantManager tenantManager, ILogManager logger)
        {
            _orders = orders;
            _permissions = permissions;
            _accessor = accessor;
            _logger = logger;
            _alias = tenantManager.GetAlias();
        }

        private void Authorize(int moduleId)
        {
            if (!_permissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, moduleId, PermissionNames.Edit))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Order Access Attempt {ModuleId}", moduleId);
                throw new UnauthorizedAccessException();
            }
        }

        public Task<List<Order>> GetOrdersAsync(int moduleId)
        {
            Authorize(moduleId);
            return Task.FromResult(_orders.GetOrders(moduleId));
        }

        public Task<Order> GetOrderAsync(int orderId, int moduleId)
        {
            Authorize(moduleId);
            return Task.FromResult(_orders.GetOrder(orderId, moduleId));
        }

        public Task<List<OrderItem>> GetOrderItemsAsync(int orderId, int moduleId)
        {
            Authorize(moduleId);
            return Task.FromResult(_orders.GetOrderItems(orderId, moduleId));
        }

        public Task<Order> UpdateOrderStatusAsync(int orderId, int moduleId, string status)
        {
            Authorize(moduleId);
            if (status != OrderStatuses.Pending && status != OrderStatuses.Paid &&
                status != OrderStatuses.Fulfilled && status != OrderStatuses.Cancelled)
            {
                throw new ArgumentException("Invalid order status.", nameof(status));
            }

            var current = _orders.GetOrder(orderId, moduleId);
            if (current != null && (status == OrderStatuses.Paid || status == OrderStatuses.Fulfilled) &&
                (current.PaymentState == OrderPaymentStates.Pending || current.PaymentState == OrderPaymentStates.Failed || current.PaymentState == OrderPaymentStates.Expired))
            {
                // Payment is confirmed only by Stripe; an unpaid order cannot be marked paid or fulfilled by hand.
                throw new ArgumentException("Order payment has not been confirmed.", nameof(status));
            }

            var order = _orders.UpdateStatus(orderId, moduleId, status);
            if (order != null)
            {
                _logger.Log(LogLevel.Information, this, LogFunction.Update, "Order Status Updated {OrderId} {ModuleId} {Status}", orderId, moduleId, status);
            }
            return Task.FromResult(order);
        }
    }
}
