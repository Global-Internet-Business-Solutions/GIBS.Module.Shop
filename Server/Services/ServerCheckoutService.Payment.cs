using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;
using Oqtane.Enums;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Services
{
    public partial class ServerCheckoutService
    {
        private static readonly Regex ReturnPathPattern = new(@"^[A-Za-z0-9._~\-/]{0,200}$", RegexOptions.Compiled);
        private static readonly Regex OrderNumberPattern = new(@"^GS-[0-9A-Z]{4}-[0-9A-Z]{4}-[0-9A-Z]{4}$", RegexOptions.Compiled);
        private const string OrderNumberAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        public async Task<CheckoutPaymentSession> CreatePaymentSessionAsync(int shopModuleId, CheckoutPaymentRequest request)
        {
            if (request == null) throw new CheckoutException("InvalidCart");
            var backOfficeId = ResolveBackOffice(shopModuleId);
            var returnPath = request.ReturnPath ?? string.Empty;
            if (!ReturnPathPattern.IsMatch(returnPath) || returnPath.Split('/').Any(segment => segment == "..")) throw new CheckoutException("InvalidReturn");

            var secretKey = ReadStripeSetting(backOfficeId, ShopModuleSettings.StripeSecretKey, "sk_", "rk_");
            ReadStripeSetting(backOfficeId, ShopModuleSettings.StripeWebhookSecret, "whsec_");

            var (quote, rate) = await RevalidateQuoteAsync(shopModuleId,
                new CheckoutQuoteRequest { Address = request.Address, Items = request.Items }, request.Quote, request.SelectedRateId);

            var address = request.Address;
            var user = _permissions.GetUser(_accessor.HttpContext.User);
            var order = new Order
            {
                ModuleId = backOfficeId,
                OrderNumber = NewOrderNumber(),
                UserId = user?.UserId > 0 ? user.UserId : null,
                CustomerEmail = address.Email.Trim(),
                CustomerName = address.Name.Trim(),
                ShippingAddress = FormatAddress(address),
                SubTotal = quote.Subtotal,
                TaxAmount = quote.TaxAmount,
                ShippingAmount = rate.Amount,
                TotalAmount = quote.Subtotal + quote.TaxAmount + rate.Amount,
                Status = OrderStatuses.Pending,
                PaymentState = OrderPaymentStates.Pending,
                ShippingCarrier = Truncate(rate.Carrier, 100),
                ShippingService = Truncate(rate.Service, 100)
            };
            var items = quote.Lines.Select(line => new OrderItem
            {
                ProductId = line.ProductId,
                ProductName = Truncate(line.Name, 200),
                UnitPrice = line.UnitPrice,
                Quantity = line.Quantity,
                LineTotal = line.LineTotal
            }).ToList();
            _orders.CreatePendingOrder(order, items);

            var token = _accessor.HttpContext.RequestAborted;
            var stripeStep = "customer";
            try
            {
                var customerId = await _stripe.CreateCustomerAsync(secretKey, CustomerForm(address, order), $"gibsshop-{backOfficeId}-{order.OrderNumber}-customer", token);
                stripeStep = "session";
                var baseUrl = BaseUrl(returnPath);
                var session = await _stripe.CreateCheckoutSessionAsync(secretKey,
                    SessionForm(shopModuleId, backOfficeId, order, items, quote, rate, customerId, baseUrl), $"gibsshop-{backOfficeId}-{order.OrderNumber}-session", token);
                if (!Uri.TryCreate(session.Url, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps) throw new StripeApiException(0, "invalid_response");
                _orders.AttachSession(order.OrderId, backOfficeId, session.Id);
                _logger.Log(LogLevel.Information, this, LogFunction.Create, "Checkout Session Created {OrderId} {ModuleId}", order.OrderId, backOfficeId);
                return new CheckoutPaymentSession { OrderNumber = order.OrderNumber, Url = url.AbsoluteUri };
            }
            catch (StripeApiException ex)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Create, "Checkout Session Failed {ModuleId} {Step} {Status} {Code} {Type} {Param} {Message}", backOfficeId, stripeStep, ex.StatusCode, ex.ErrorCode, ex.ErrorType, ex.ErrorParam, ex.ErrorMessage);
                _orders.DeleteUnpaidOrder(order.OrderId, backOfficeId);
                throw new CheckoutException("PaymentUnavailable");
            }
            catch (OperationCanceledException)
            {
                _orders.DeleteUnpaidOrder(order.OrderId, backOfficeId);
                throw;
            }
        }

        public async Task<OrderPaymentStatus> GetPaymentStatusAsync(int shopModuleId, string orderNumber)
        {
            var backOfficeId = ResolveBackOffice(shopModuleId);
            if (string.IsNullOrEmpty(orderNumber) || !OrderNumberPattern.IsMatch(orderNumber)) throw new CheckoutException("NotFound");
            var order = _orders.GetByOrderNumber(backOfficeId, orderNumber);
            if (order == null || order.PaymentState == OrderPaymentStates.None) throw new CheckoutException("NotFound");

            if (order.PaymentState == OrderPaymentStates.Pending && !string.IsNullOrEmpty(order.StripeSessionId))
            {
                await ReconcileAsync(backOfficeId, order);
                order = _orders.GetByOrderNumber(backOfficeId, orderNumber) ?? order;
            }
            return new OrderPaymentStatus { OrderNumber = order.OrderNumber, PaymentState = order.PaymentState };
        }

        // Asks Stripe directly for the session so a payment is confirmed even if the webhook is delayed or cannot reach this site.
        // The result is applied through the same transactional path as the webhook, so applying it twice is harmless.
        private async Task ReconcileAsync(int backOfficeId, Order order)
        {
            try
            {
                var secretKey = ReadStripeSetting(backOfficeId, ShopModuleSettings.StripeSecretKey, "sk_", "rk_");
                var session = await _stripe.GetCheckoutSessionAsync(secretKey, order.StripeSessionId, _accessor.HttpContext.RequestAborted);
                if (session.Id != order.StripeSessionId) return;
                var outcome = session.PaymentStatus == "paid" ? "paid" : session.Status == "expired" ? "expired" : null;
                if (outcome == null) return;
                var result = _orders.ApplyStripeEvent(backOfficeId, $"reconcile:{session.Id}:{outcome}", "reconcile.checkout.session", session);
                _logger.Log(LogLevel.Information, this, LogFunction.Update, "Order Payment Reconciled {OrderId} {ModuleId} {Result}", order.OrderId, backOfficeId, result.Result);
            }
            catch (CheckoutException)
            {
                // Payment credentials are not configured; the webhook remains the only path.
            }
            catch (StripeApiException ex)
            {
                _logger.Log(LogLevel.Warning, this, LogFunction.Update, "Order Payment Reconcile Failed {OrderId} {ModuleId} {Status} {Code}", order.OrderId, backOfficeId, ex.StatusCode, ex.ErrorCode);
            }
        }

        private string ReadStripeSetting(int backOfficeId, string name, params string[] prefixes)
        {
            var setting = _settings.GetSetting(EntityNames.Module, backOfficeId, name);
            var value = setting?.SettingValue?.Trim();
            if (setting == null || !setting.IsPrivate || string.IsNullOrEmpty(value) || value.Any(char.IsWhiteSpace) || !prefixes.Any(prefix => value.StartsWith(prefix, StringComparison.Ordinal)))
            {
                throw new CheckoutException("PaymentNotConfigured");
            }
            return value;
        }

        private string BaseUrl(string returnPath)
        {
            var protocol = _alias.Protocol ?? (_accessor.HttpContext.Request.IsHttps ? "https://" : "http://");
            var path = returnPath.Trim('/');
            return $"{protocol}{_alias.Name.TrimEnd('/')}/{path}";
        }

        private static List<KeyValuePair<string, string>> CustomerForm(CheckoutAddress address, Order order)
        {
            var form = new List<KeyValuePair<string, string>>();
            void Add(string key, string value) { if (!string.IsNullOrWhiteSpace(value)) form.Add(new(key, value.Trim())); }
            Add("email", address.Email);
            Add("name", address.Name);
            Add("metadata[order_number]", order.OrderNumber);
            foreach (var prefix in new[] { "address", "shipping[address]" })
            {
                Add($"{prefix}[line1]", address.Street1);
                Add($"{prefix}[line2]", address.Street2);
                Add($"{prefix}[city]", address.City);
                Add($"{prefix}[state]", address.State);
                Add($"{prefix}[postal_code]", address.Zip);
                Add($"{prefix}[country]", "US");
            }
            Add("shipping[name]", address.Name);
            return form;
        }

        private static List<KeyValuePair<string, string>> SessionForm(int shopModuleId, int backOfficeId, Order order, List<OrderItem> items, CheckoutQuote quote, ShippingRate rate, string customerId, string baseUrl)
        {
            var form = new List<KeyValuePair<string, string>>();
            void Add(string key, string value) => form.Add(new(key, value));
            Add("mode", "payment");
            Add("client_reference_id", order.OrderNumber);
            Add("customer", customerId);
            Add("expires_at", DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
            Add("success_url", $"{baseUrl}?shop{shopModuleId}order={Uri.EscapeDataString(order.OrderNumber)}");
            Add("cancel_url", $"{baseUrl}?shop{shopModuleId}checkout=1&shop{shopModuleId}cancelled=1");
            Add("metadata[order_number]", order.OrderNumber);
            Add("metadata[order_id]", order.OrderId.ToString(CultureInfo.InvariantCulture));
            Add("metadata[module_id]", backOfficeId.ToString(CultureInfo.InvariantCulture));
            for (var index = 0; index < items.Count; index++)
            {
                var item = items[index];
                var prefix = $"line_items[{index}]";
                Add($"{prefix}[quantity]", item.Quantity.ToString(CultureInfo.InvariantCulture));
                Add($"{prefix}[price_data][currency]", "usd");
                Add($"{prefix}[price_data][unit_amount]", Cents(item.UnitPrice));
                Add($"{prefix}[price_data][product_data][name]", item.ProductName);
                if (item.ProductId.HasValue) Add($"{prefix}[price_data][product_data][metadata][product_id]", item.ProductId.Value.ToString(CultureInfo.InvariantCulture));
            }
            if (quote.TaxAmount > 0)
            {
                // Tax is calculated by this module and charged as its own line so it is itemized on the Stripe page.
                var prefix = $"line_items[{items.Count}]";
                Add($"{prefix}[quantity]", "1");
                Add($"{prefix}[price_data][currency]", "usd");
                Add($"{prefix}[price_data][unit_amount]", Cents(quote.TaxAmount));
                Add($"{prefix}[price_data][product_data][name]", $"{quote.TaxLabel} ({quote.TaxPercentage.ToString("0.####", CultureInfo.InvariantCulture)}%)");
            }
            const string shipping = "shipping_options[0][shipping_rate_data]";
            Add($"{shipping}[type]", "fixed_amount");
            Add($"{shipping}[display_name]", Truncate($"{rate.Carrier} {rate.Service}", 100));
            Add($"{shipping}[fixed_amount][amount]", Cents(rate.Amount));
            Add($"{shipping}[fixed_amount][currency]", "usd");
            return form;
        }

        private static string Cents(decimal amount) => decimal.Round(amount * 100m, 0).ToString("0", CultureInfo.InvariantCulture);

        private static string FormatAddress(CheckoutAddress address)
        {
            var lines = new List<string> { address.Name.Trim(), address.Street1.Trim() };
            if (!string.IsNullOrWhiteSpace(address.Street2)) lines.Add(address.Street2.Trim());
            lines.Add($"{address.City.Trim()}, {address.State} {address.Zip.Trim()}");
            lines.Add("United States");
            return string.Join("\n", lines);
        }

        private static string NewOrderNumber()
        {
            Span<char> chars = stackalloc char[12];
            for (var index = 0; index < chars.Length; index++)
            {
                chars[index] = OrderNumberAlphabet[RandomNumberGenerator.GetInt32(OrderNumberAlphabet.Length)];
            }
            return $"GS-{new string(chars[..4])}-{new string(chars[4..8])}-{new string(chars[8..])}";
        }

        private static string Truncate(string value, int length) => value == null || value.Length <= length ? value : value[..length];
    }
}
