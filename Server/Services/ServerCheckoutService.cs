using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;
using GIBS.Module.Shop.Repository;
using Microsoft.AspNetCore.Http;
using Oqtane.Infrastructure;
using Oqtane.Models;
using Oqtane.Repository;
using Oqtane.Security;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Services
{
    public partial class ServerCheckoutService : ICheckoutService
    {
        public const string ShippoClient = "GIBS.Shop.Shippo";
        private readonly IProductRepository _products;
        private readonly IModuleRepository _modules;
        private readonly ISettingRepository _settings;
        private readonly IUserPermissions _permissions;
        private readonly IHttpContextAccessor _accessor;
        private readonly ILogManager _logger;
        private readonly IHttpClientFactory _httpClients;
        private readonly CheckoutRateLimiter _limiter;
        private readonly IOrderPaymentRepository _orders;
        private readonly IStripeApi _stripe;
        private readonly Alias _alias;

        public ServerCheckoutService(IProductRepository products, IModuleRepository modules, ISettingRepository settings,
            IUserPermissions permissions, IHttpContextAccessor accessor, ILogManager logger, IHttpClientFactory httpClients, ITenantManager tenantManager, CheckoutRateLimiter limiter,
            IOrderPaymentRepository orders, IStripeApi stripe)
        {
            _orders = orders;
            _stripe = stripe;
            _products = products;
            _modules = modules;
            _settings = settings;
            _permissions = permissions;
            _accessor = accessor;
            _logger = logger;
            _httpClients = httpClients;
            _limiter = limiter;
            _alias = tenantManager.GetAlias();
        }

        public async Task<(CheckoutQuote Quote, ShippingRate Rate)> RevalidateQuoteAsync(
            int shopModuleId, CheckoutQuoteRequest request, CheckoutQuote displayedQuote, string selectedRateId)
        {
            if (displayedQuote?.Lines == null || displayedQuote.Rates == null || string.IsNullOrWhiteSpace(selectedRateId) ||
                displayedQuote.Lines.Any(line => line == null) || displayedQuote.Rates.Any(rate => rate == null) ||
                displayedQuote.Lines.Select(line => line.ProductId).Distinct().Count() != displayedQuote.Lines.Count ||
                displayedQuote.Rates.Count(rate => rate.Id == selectedRateId) != 1)
            {
                throw new CheckoutException("QuoteChanged");
            }

            var selected = displayedQuote.Rates.Single(rate => rate.Id == selectedRateId);
            var current = await GetQuoteAsync(shopModuleId, request);
            if (displayedQuote.Subtotal != current.Subtotal || displayedQuote.TaxAmount != current.TaxAmount ||
                displayedQuote.TaxPercentage != current.TaxPercentage || displayedQuote.TaxLabel != current.TaxLabel ||
                displayedQuote.Lines.Count != current.Lines.Count ||
                current.Lines.Any(line => !displayedQuote.Lines.Any(displayed => displayed.ProductId == line.ProductId &&
                    displayed.Name == line.Name && displayed.Quantity == line.Quantity && displayed.UnitPrice == line.UnitPrice &&
                    displayed.LineTotal == line.LineTotal)))
            {
                throw new CheckoutException("QuoteChanged");
            }

            var rate = current.Rates.FirstOrDefault(candidate =>
                string.Equals(candidate.Carrier, selected.Carrier, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(candidate.Service, selected.Service, StringComparison.OrdinalIgnoreCase) &&
                candidate.Amount == selected.Amount);
            if (rate == null) throw new CheckoutException("QuoteChanged");
            return (current, rate);
        }

        private int ResolveBackOffice(int shopModuleId)
        {
            try
            {
                return CatalogAccess.Resolve(shopModuleId, _alias, _modules, _settings, _permissions, _accessor, _logger);
            }
            catch (InvalidOperationException)
            {
                throw new CheckoutException("NotConfigured");
            }
        }

        public async Task<CheckoutQuote> GetQuoteAsync(int shopModuleId, CheckoutQuoteRequest request)
        {
            var backOfficeId = ResolveBackOffice(shopModuleId);
            using var lease = _limiter.Acquire(_accessor.HttpContext);
            if (!lease.IsAcquired) throw new CheckoutException("RateLimited");

            if (request?.Address == null || !Validator.TryValidateObject(request.Address, new ValidationContext(request.Address), null, true) ||
                !UsAddressRules.IsValidState(request.Address.State) || !UsAddressRules.IsValidZip(request.Address.Zip))
            {
                throw new CheckoutException("InvalidAddress");
            }
            if (request.Items == null || request.Items.Count == 0 || request.Items.Count > 100 ||
                request.Items.Any(item => item == null || item.ProductId <= 0 || item.Quantity <= 0) ||
                request.Items.Select(item => item.ProductId).Distinct().Count() != request.Items.Count)
            {
                throw new CheckoutException("InvalidCart");
            }

            var catalog = _products.GetActiveProducts(backOfficeId).ToDictionary(product => product.ProductId);
            var lines = new List<CheckoutLine>();
            decimal subtotal = 0;
            long itemWeight = 0;
            try
            {
                foreach (var item in request.Items)
                {
                    if (!catalog.TryGetValue(item.ProductId, out var product) || string.IsNullOrWhiteSpace(product.Name) || product.Inventory < item.Quantity ||
                        product.WeightOunces <= 0 || product.Price < 0 || decimal.Round(product.Price, 2) != product.Price)
                    {
                        throw new CheckoutException("Unavailable");
                    }
                    var total = checked(product.Price * item.Quantity);
                    subtotal = checked(subtotal + total);
                    itemWeight = checked(itemWeight + checked((long)product.WeightOunces * item.Quantity));
                    lines.Add(new CheckoutLine { ProductId = product.ProductId, Name = product.Name, Quantity = item.Quantity, UnitPrice = product.Price, LineTotal = total });
                }
            }
            catch (OverflowException)
            {
                throw new CheckoutException("InvalidCart");
            }

            var token = _settings.GetSetting(EntityNames.Module, backOfficeId, ShopModuleSettings.ShippoApiToken);
            var settings = _settings.GetSettings(EntityNames.Module, backOfficeId).ToDictionary(item => item.SettingName, item => item.SettingValue);
            string Get(string name) => settings.TryGetValue(name, out var value) ? value?.Trim() : null;
            if (!SalesTax.TryParsePercentage(Get(ShopModuleSettings.TaxPercentage), out var taxPercentage)) throw new CheckoutException("NotConfigured");
            decimal taxAmount;
            try { taxAmount = checked(SalesTax.Calculate(subtotal, taxPercentage)); }
            catch (OverflowException) { throw new CheckoutException("InvalidCart"); }
            var taxLabel = taxAmount > 0 ? SalesTax.NormalizeLabel(Get(ShopModuleSettings.TaxLabel)) : null;
            bool Dimension(string name, out decimal value) => decimal.TryParse(Get(name), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value) && value >= 0.01m && value <= 10000m && decimal.Round(value, 2) == value;
            if (!bool.TryParse(Get(ShopModuleSettings.EnableUpsRates) ?? bool.TrueString, out var enableUps) ||
                !bool.TryParse(Get(ShopModuleSettings.EnableUspsRates) ?? bool.TrueString, out var enableUsps) ||
                !bool.TryParse(Get(ShopModuleSettings.EnableOtherCarrierRates) ?? bool.TrueString, out var enableOtherCarriers))
            {
                throw new CheckoutException("NotConfigured");
            }
            var additionalCarriers = (Get(ShopModuleSettings.AdditionalShippingCarriers) ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var fromName = Get(ShopModuleSettings.ShipFromName);
            var fromStreet = Get(ShopModuleSettings.ShipFromStreet1);
            var fromCity = Get(ShopModuleSettings.ShipFromCity);
            var fromState = Get(ShopModuleSettings.ShipFromState);
            var fromZip = Get(ShopModuleSettings.ShipFromZip);
            if (token == null || !token.IsPrivate || string.IsNullOrWhiteSpace(token.SettingValue) || token.SettingValue.Any(char.IsWhiteSpace) ||
                string.IsNullOrWhiteSpace(fromName) || string.IsNullOrWhiteSpace(fromStreet) || string.IsNullOrWhiteSpace(fromCity) ||
                !UsAddressRules.IsValidState(fromState) || !UsAddressRules.IsValidZip(fromZip) || Get(ShopModuleSettings.ShipFromCountry) != "US" ||
                !Dimension(ShopModuleSettings.BoxLengthInches, out var length) || !Dimension(ShopModuleSettings.BoxWidthInches, out var width) ||
                !Dimension(ShopModuleSettings.BoxHeightInches, out var height) ||
                !int.TryParse(Get(ShopModuleSettings.BoxWeightOunces), NumberStyles.None, CultureInfo.InvariantCulture, out var boxWeight) || boxWeight < 0)
            {
                throw new CheckoutException("NotConfigured");
            }
            long totalWeight;
            try { totalWeight = checked(itemWeight + boxWeight); }
            catch (OverflowException) { throw new CheckoutException("InvalidCart"); }

            var address = request.Address;
            var payload = new
            {
                address_from = new { name = fromName, company = Get(ShopModuleSettings.ShipFromCompany), street1 = fromStreet,
                    street2 = Get(ShopModuleSettings.ShipFromStreet2), city = fromCity, state = fromState, zip = fromZip, country = "US" },
                address_to = new { name = address.Name.Trim(), street1 = address.Street1.Trim(), street2 = address.Street2?.Trim(),
                    city = address.City.Trim(), state = address.State, zip = address.Zip.Trim(), country = "US" },
                parcels = new[] { new { length = length.ToString(CultureInfo.InvariantCulture), width = width.ToString(CultureInfo.InvariantCulture),
                    height = height.ToString(CultureInfo.InvariantCulture), distance_unit = "in", weight = totalWeight.ToString(CultureInfo.InvariantCulture), mass_unit = "oz" } },
                @async = false
            };
            try
            {
                using var message = new HttpRequestMessage(HttpMethod.Post, "https://api.goshippo.com/shipments/");
                message.Headers.Authorization = new AuthenticationHeaderValue("ShippoToken", token.SettingValue);
                message.Content = JsonContent.Create(payload);
                using var response = await _httpClients.CreateClient(ShippoClient).SendAsync(message, HttpCompletionOption.ResponseHeadersRead, _accessor.HttpContext.RequestAborted);
                if (!response.IsSuccessStatusCode) throw new CheckoutException("ShippingUnavailable");
                await using var stream = await response.Content.ReadAsStreamAsync(_accessor.HttpContext.RequestAborted);
                using var document = await JsonDocument.ParseAsync(stream, cancellationToken: _accessor.HttpContext.RequestAborted);
                var root = document.RootElement;
                if (!root.TryGetProperty("status", out var status) || status.GetString() != "SUCCESS" ||
                    !root.TryGetProperty("rates", out var ratesElement) || ratesElement.ValueKind != JsonValueKind.Array)
                {
                    throw new CheckoutException("ShippingUnavailable");
                }
                var rates = new List<ShippingRate>();
                foreach (var rate in ratesElement.EnumerateArray())
                {
                    if (!rate.TryGetProperty("currency", out var currency) || currency.ValueKind != JsonValueKind.String)
                    {
                        throw new CheckoutException("ShippingUnavailable");
                    }
                    if (currency.GetString() != "USD") continue;
                    if (!rate.TryGetProperty("object_id", out var id) || string.IsNullOrWhiteSpace(id.GetString()) ||
                        !rate.TryGetProperty("provider", out var provider) || string.IsNullOrWhiteSpace(provider.GetString()) ||
                        !rate.TryGetProperty("servicelevel", out var level) || !level.TryGetProperty("name", out var name) || string.IsNullOrWhiteSpace(name.GetString()) ||
                        !rate.TryGetProperty("amount", out var amountValue) || !decimal.TryParse(amountValue.GetString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
                        amount < 0 || decimal.Round(amount, 2) != amount)
                    {
                        throw new CheckoutException("ShippingUnavailable");
                    }
                    var carrier = provider.GetString().Trim();
                    var enabled = carrier.Equals("UPS", StringComparison.OrdinalIgnoreCase) ? enableUps :
                        carrier.Equals("USPS", StringComparison.OrdinalIgnoreCase) ? enableUsps :
                        enableOtherCarriers || additionalCarriers.Contains(carrier);
                    if (!enabled) continue;
                    try { _ = checked(subtotal + taxAmount + amount); }
                    catch (OverflowException) { throw new CheckoutException("ShippingUnavailable"); }
                    int? days = rate.TryGetProperty("estimated_days", out var estimated) && estimated.ValueKind == JsonValueKind.Number && estimated.TryGetInt32(out var parsedDays) && parsedDays >= 0 ? parsedDays : null;
                    rates.Add(new ShippingRate { Id = id.GetString(), Carrier = carrier, Service = name.GetString(), Amount = amount, EstimatedDays = days });
                }
                if (rates.Count == 0) throw new CheckoutException("NoRates");
                return new CheckoutQuote { Lines = lines, Subtotal = subtotal, TaxLabel = taxLabel, TaxPercentage = taxPercentage, TaxAmount = taxAmount, Rates = rates.OrderBy(rate => rate.Amount).ToList() };
            }
            catch (HttpRequestException) { throw new CheckoutException("ShippingUnavailable"); }
            catch (TaskCanceledException) { throw new CheckoutException("ShippingUnavailable"); }
            catch (JsonException) { throw new CheckoutException("ShippingUnavailable"); }
            catch (InvalidOperationException) { throw new CheckoutException("ShippingUnavailable"); }
            catch (FormatException) { throw new CheckoutException("ShippingUnavailable"); }
        }
    }
}
