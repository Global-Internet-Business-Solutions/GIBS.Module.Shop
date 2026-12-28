using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Net;
using System.Text;
using GIBS.Module.Shop.Models;
using Oqtane.Models;

namespace GIBS.Module.Shop.Services
{
    internal static class OrderNotifications
    {
        public static bool IsValidEmail(string email) => email.Length <= 254 && new EmailAddressAttribute().IsValid(email);

        public static Notification ForBuyer(int siteId, Order order, List<OrderItem> items)
        {
            var body = new StringBuilder();
            body.Append("<p>Thank you. We have received your payment.</p>");
            if (!string.IsNullOrEmpty(order.ReviewReason))
            {
                body.Append("<p>Your order requires review before it can be fulfilled.</p>");
            }
            AppendOrder(body, order, items);
            return new Notification(siteId, string.Empty, order.CustomerEmail, $"Order confirmation {order.OrderNumber}", body.ToString());
        }

        public static Notification ForAdministrator(int siteId, string email, Order order, List<OrderItem> items)
        {
            var body = new StringBuilder();
            body.Append("<p>A customer has paid for an order.</p>");
            body.Append("<p>Customer email: ").Append(Encode(order.CustomerEmail)).Append("</p>");
            if (!string.IsNullOrEmpty(order.ReviewReason))
            {
                body.Append("<p><strong>Needs review:</strong> ").Append(Encode(order.ReviewReason)).Append("</p>");
            }
            AppendOrder(body, order, items);
            return new Notification(siteId, "Shop administrator", email, $"Paid order {order.OrderNumber}", body.ToString());
        }

        private static void AppendOrder(StringBuilder body, Order order, List<OrderItem> items)
        {
            body.Append("<h2>Order ").Append(Encode(order.OrderNumber)).Append("</h2><ul>");
            foreach (var item in items)
            {
                body.Append("<li>").Append(Encode(item.ProductName)).Append(" &times; ")
                    .Append(item.Quantity.ToString(CultureInfo.InvariantCulture)).Append(" - ")
                    .Append(Money(item.LineTotal)).Append("</li>");
            }
            body.Append("</ul><p>Subtotal: ").Append(Money(order.SubTotal))
                .Append("<br />Tax: ").Append(Money(order.TaxAmount))
                .Append("<br />Shipping: ").Append(Money(order.ShippingAmount))
                .Append("<br /><strong>Order total (USD): ").Append(Money(order.TotalAmount)).Append("</strong></p>");
            body.Append("<p>Shipping method: ").Append(Encode($"{order.ShippingCarrier} {order.ShippingService}".Trim()))
                .Append("<br />Ship to:<br />").Append(Encode(order.ShippingAddress).Replace("\n", "<br />"))
                .Append("</p>");
        }

        private static string Encode(string value) => WebUtility.HtmlEncode(value ?? string.Empty);
        private static string Money(decimal amount) => amount.ToString("C2", CultureInfo.GetCultureInfo("en-US"));
    }
}
