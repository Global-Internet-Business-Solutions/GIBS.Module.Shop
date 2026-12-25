using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;
using GIBS.Module.Shop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Oqtane.Controllers;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Controllers
{
    [Route(ControllerRoutes.ApiRoute)]
    [Authorize(Policy = PolicyNames.EditModule)]
    public class OrdersController : ModuleControllerBase
    {
        private readonly IOrderService _orders;

        public OrdersController(IOrderService orders, ILogManager logger, IHttpContextAccessor accessor) : base(logger, accessor)
        {
            _orders = orders;
        }

        [HttpGet("{moduleId}")]
        public async Task<ActionResult<List<Order>>> GetOrders(int moduleId)
        {
            if (!IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Order List Attempt {ModuleId}", moduleId);
                return Forbid();
            }
            return Ok(await _orders.GetOrdersAsync(moduleId));
        }

        [HttpGet("{moduleId}/{orderId}")]
        public async Task<ActionResult<Order>> GetOrder(int moduleId, int orderId)
        {
            if (!IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Order Get Attempt {ModuleId} {OrderId}", moduleId, orderId);
                return Forbid();
            }
            var order = await _orders.GetOrderAsync(orderId, moduleId);
            return order == null ? NotFound() : Ok(order);
        }

        [HttpGet("{moduleId}/{orderId}/items")]
        public async Task<ActionResult<List<OrderItem>>> GetItems(int moduleId, int orderId)
        {
            if (!IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Order Items Attempt {ModuleId} {OrderId}", moduleId, orderId);
                return Forbid();
            }
            if (await _orders.GetOrderAsync(orderId, moduleId) == null)
            {
                return NotFound();
            }
            return Ok(await _orders.GetOrderItemsAsync(orderId, moduleId));
        }

        [HttpPut("{moduleId}/{orderId}/status")]
        public async Task<ActionResult<Order>> UpdateStatus(int moduleId, int orderId, [FromBody] string status)
        {
            if (!IsAuthorizedEntityId(EntityNames.Module, moduleId))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Order Update Attempt {ModuleId} {OrderId}", moduleId, orderId);
                return Forbid();
            }
            try
            {
                var order = await _orders.UpdateOrderStatusAsync(orderId, moduleId, status);
                return order == null ? NotFound() : Ok(order);
            }
            catch (ArgumentException)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Update, "Invalid Order Status {ModuleId} {OrderId}", moduleId, orderId);
                return BadRequest(new { error = "Invalid order status." });
            }
        }
    }
}
