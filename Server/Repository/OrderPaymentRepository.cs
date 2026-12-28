using System;
using System.Collections.Generic;
using System.Linq;
using GIBS.Module.Shop.Models;
using GIBS.Module.Shop.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Oqtane.Infrastructure;
using Oqtane.Repository;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Repository
{
    public enum StripeEventResult
    {
        Applied,
        Duplicate,
        Ignored
    }

    public class StripeEventOutcome
    {
        public StripeEventResult Result { get; set; }
        public int? OrderId { get; set; }
        public string Detail { get; set; }
    }

    public interface IOrderPaymentRepository
    {
        Order CreatePendingOrder(Order order, List<OrderItem> items);
        void AttachSession(int orderId, int moduleId, string sessionId);
        void DeleteUnpaidOrder(int orderId, int moduleId);
        Order GetByOrderNumber(int moduleId, string orderNumber);
        StripeEventOutcome ApplyStripeEvent(int moduleId, string eventId, string eventType, StripeCheckoutSession session);
    }

    public class OrderPaymentRepository : IOrderPaymentRepository
    {
        private readonly IDbContextFactory<ShopContext> _factory;
        private readonly ISettingRepository _settings;
        private readonly ITenantManager _tenantManager;
        private readonly ILogger<OrderPaymentRepository> _logger;

        public OrderPaymentRepository(IDbContextFactory<ShopContext> factory, ISettingRepository settings, ITenantManager tenantManager,
            ILogger<OrderPaymentRepository> logger)
        {
            _factory = factory;
            _settings = settings;
            _tenantManager = tenantManager;
            _logger = logger;
        }

        public Order CreatePendingOrder(Order order, List<OrderItem> items)
        {
            using var db = _factory.CreateDbContext();
            using var transaction = db.Database.BeginTransaction();
            db.Orders.Add(order);
            db.SaveChanges();
            foreach (var item in items)
            {
                item.OrderId = order.OrderId;
                db.OrderItems.Add(item);
            }
            db.SaveChanges();
            transaction.Commit();
            return order;
        }

        public void AttachSession(int orderId, int moduleId, string sessionId)
        {
            using var db = _factory.CreateDbContext();
            db.Orders.Where(order => order.OrderId == orderId && order.ModuleId == moduleId && order.PaymentState == OrderPaymentStates.Pending && order.StripeSessionId == null)
                .ExecuteUpdate(set => set.SetProperty(order => order.StripeSessionId, sessionId));
        }

        public void DeleteUnpaidOrder(int orderId, int moduleId)
        {
            using var db = _factory.CreateDbContext();
            using var transaction = db.Database.BeginTransaction();
            var orders = db.Orders.Where(order => order.OrderId == orderId && order.ModuleId == moduleId && order.PaymentState == OrderPaymentStates.Pending && order.StripeSessionId == null);
            db.OrderItems.Where(item => orders.Any(order => order.OrderId == item.OrderId)).ExecuteDelete();
            orders.ExecuteDelete();
            transaction.Commit();
        }

        public Order GetByOrderNumber(int moduleId, string orderNumber)
        {
            using var db = _factory.CreateDbContext();
            return db.Orders.AsNoTracking().FirstOrDefault(order => order.ModuleId == moduleId && order.OrderNumber == orderNumber);
        }

        public StripeEventOutcome ApplyStripeEvent(int moduleId, string eventId, string eventType, StripeCheckoutSession session)
        {
            using var db = _factory.CreateDbContext();
            if (db.StripeEvents.AsNoTracking().Any(item => item.ModuleId == moduleId && item.EventId == eventId))
            {
                return new StripeEventOutcome { Result = StripeEventResult.Duplicate };
            }

            var siteId = _tenantManager.GetAlias()?.SiteId ?? throw new InvalidOperationException("Site context is required for order notifications.");
            var notificationEmail = _settings.GetSetting(EntityNames.Module, moduleId, ShopModuleSettings.NotificationEmail)?.SettingValue?.Trim();
            using var transaction = db.Database.BeginTransaction();
            var record = new StripeEvent { ModuleId = moduleId, EventId = eventId, EventType = eventType, ProcessedOn = DateTime.UtcNow };
            db.StripeEvents.Add(record);
            try
            {
                db.SaveChanges();
            }
            catch (DbUpdateException)
            {
                // A concurrent delivery of the same event holds the unique key; treat it as a duplicate.
                transaction.Rollback();
                using var check = _factory.CreateDbContext();
                if (check.StripeEvents.AsNoTracking().Any(item => item.ModuleId == moduleId && item.EventId == eventId))
                {
                    return new StripeEventOutcome { Result = StripeEventResult.Duplicate };
                }
                throw;
            }

            var outcome = Apply(db, moduleId, eventType, session, siteId, notificationEmail);
            record.OrderId = outcome.OrderId;
            record.Outcome = Truncate(outcome.Detail, 500);
            db.SaveChanges();
            transaction.Commit();
            return outcome;
        }

        private StripeEventOutcome Apply(ShopContext db, int moduleId, string eventType, StripeCheckoutSession session, int siteId, string notificationEmail)
        {
            var order = db.Orders.FirstOrDefault(item => item.ModuleId == moduleId && item.StripeSessionId == session.Id);
            if (order == null && !string.IsNullOrEmpty(session.ClientReferenceId))
            {
                order = db.Orders.FirstOrDefault(item => item.ModuleId == moduleId && item.OrderNumber == session.ClientReferenceId);
            }
            if (order == null)
            {
                return new StripeEventOutcome { Result = StripeEventResult.Ignored, Detail = "No matching order." };
            }
            if (order.OrderNumber != session.ClientReferenceId || order.PaymentState == OrderPaymentStates.None ||
                (!string.IsNullOrEmpty(order.StripeSessionId) && order.StripeSessionId != session.Id))
            {
                return new StripeEventOutcome { Result = StripeEventResult.Ignored, OrderId = order.OrderId, Detail = "Session does not belong to the order." };
            }
            order.StripeSessionId = session.Id;

            string detail;
            if (order.PaymentState == OrderPaymentStates.Paid)
            {
                detail = "Order was already paid.";
            }
            else if (session.PaymentStatus == "paid")
            {
                detail = MarkPaid(db, moduleId, order, session, siteId, notificationEmail);
            }
            else if (eventType == "checkout.session.async_payment_failed")
            {
                detail = Close(db, order, OrderPaymentStates.Failed);
            }
            else if (session.Status == "expired")
            {
                detail = Close(db, order, OrderPaymentStates.Expired);
            }
            else
            {
                detail = "Payment is not complete.";
            }
            order.ModifiedOn = DateTime.UtcNow;
            order.ModifiedBy = "Stripe";
            return new StripeEventOutcome { Result = StripeEventResult.Applied, OrderId = order.OrderId, Detail = detail };
        }

        private static string Close(ShopContext db, Order order, string state)
        {
            if (order.PaymentState != OrderPaymentStates.Pending) return "No change.";
            // The conditional update claims the transition so a concurrent payment confirmation cannot be overwritten.
            var claimed = db.Orders.Where(item => item.OrderId == order.OrderId && item.PaymentState == OrderPaymentStates.Pending)
                .ExecuteUpdate(set => set.SetProperty(item => item.PaymentState, state));
            if (claimed == 0) return "No change.";
            order.PaymentState = state;
            if (order.Status == OrderStatuses.Pending) order.Status = OrderStatuses.Cancelled;
            return "Payment " + state.ToLowerInvariant() + ".";
        }

        private string MarkPaid(ShopContext db, int moduleId, Order order, StripeCheckoutSession session, int siteId, string notificationEmail)
        {
            // Claim the transition first: the webhook and the return page can both confirm the same payment, and only one may apply it.
            var claimed = db.Orders.Where(item => item.OrderId == order.OrderId && item.PaymentState != OrderPaymentStates.Paid)
                .ExecuteUpdate(set => set.SetProperty(item => item.PaymentState, OrderPaymentStates.Paid));
            if (claimed == 0) return "Order was already paid.";

            var review = new List<string>();
            // Tax is charged by this module as its own line item, so Stripe's subtotal includes it and Stripe itself reports no tax.
            var amountsMatch = session.Currency == "usd" && session.AmountSubtotal == Cents(order.SubTotal) + Cents(order.TaxAmount) &&
                session.AmountShipping == Cents(order.ShippingAmount) && session.AmountTax == 0 &&
                session.AmountTotal == session.AmountSubtotal + session.AmountShipping && session.AmountTotal == Cents(order.TotalAmount);
            if (!amountsMatch) review.Add("Stripe amounts differ from the order.");
            if (session.Currency == "usd")
            {
                order.TotalAmount = session.AmountTotal / 100m;
            }

            var shortages = new List<string>();
            var items = db.OrderItems.AsNoTracking().Where(line => line.OrderId == order.OrderId).OrderBy(line => line.OrderItemId).ToList();
            foreach (var item in items)
            {
                if (item.ProductId == null)
                {
                    shortages.Add(item.ProductName);
                    continue;
                }
                var productId = item.ProductId.Value;
                var quantity = item.Quantity;
                var decremented = db.Shop.Where(product => product.ProductId == productId && product.ModuleId == moduleId && product.Inventory >= quantity)
                    .ExecuteUpdate(set => set.SetProperty(product => product.Inventory, product => product.Inventory - quantity));
                if (decremented == 0)
                {
                    db.Shop.Where(product => product.ProductId == productId && product.ModuleId == moduleId && product.Inventory > 0)
                        .ExecuteUpdate(set => set.SetProperty(product => product.Inventory, 0));
                    shortages.Add(item.ProductName);
                }
            }
            if (shortages.Count > 0) review.Add("Insufficient inventory: " + string.Join(", ", shortages) + ".");

            if (order.Status == OrderStatuses.Cancelled) review.Add("Payment received for a cancelled order.");
            else if (order.Status == OrderStatuses.Pending) order.Status = OrderStatuses.Paid;

            order.PaymentState = OrderPaymentStates.Paid;
            order.PaymentReference = Truncate(session.PaymentIntentId, 200);
            order.PaidOn = DateTime.UtcNow;
            order.ReviewReason = review.Count == 0 ? null : Truncate(string.Join(" ", review), 500);
            db.Notifications.Add(OrderNotifications.ForBuyer(siteId, order, items));
            if (!string.IsNullOrEmpty(notificationEmail))
            {
                if (OrderNotifications.IsValidEmail(notificationEmail))
                    db.Notifications.Add(OrderNotifications.ForAdministrator(siteId, notificationEmail, order, items));
                else
                    _logger.LogWarning("Invalid order notification email for BackOffice module {ModuleId}", moduleId);
            }
            return review.Count == 0 ? "Payment recorded." : "Payment recorded; review required.";
        }

        private static long Cents(decimal amount) => (long)decimal.Round(amount * 100m, 0);

        private static string Truncate(string value, int length) => value == null || value.Length <= length ? value : value[..length];
    }
}
