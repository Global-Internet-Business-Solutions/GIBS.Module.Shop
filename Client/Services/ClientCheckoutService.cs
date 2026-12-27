using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;
using Oqtane.Services;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Services
{
    public class ClientCheckoutService : ServiceBase, ICheckoutService
    {
        public ClientCheckoutService(HttpClient http, SiteState siteState) : base(http, siteState) { }

        public async Task<CheckoutQuote> GetQuoteAsync(int shopModuleId, CheckoutQuoteRequest request)
        {
            var url = CreateAuthorizationPolicyUrl($"{CreateApiUrl("Checkout")}/quote/{shopModuleId}", EntityNames.Module, shopModuleId);
            using var response = await GetHttpClient().PostAsJsonAsync(url, request);
            return await ReadAsync<CheckoutQuote>(response);
        }

        public async Task<CheckoutPaymentSession> CreatePaymentSessionAsync(int shopModuleId, CheckoutPaymentRequest request)
        {
            var url = CreateAuthorizationPolicyUrl($"{CreateApiUrl("Checkout")}/payment/{shopModuleId}", EntityNames.Module, shopModuleId);
            using var response = await GetHttpClient().PostAsJsonAsync(url, request);
            return await ReadAsync<CheckoutPaymentSession>(response);
        }

        public async Task<OrderPaymentStatus> GetPaymentStatusAsync(int shopModuleId, string orderNumber)
        {
            var url = CreateAuthorizationPolicyUrl($"{CreateApiUrl("Checkout")}/status/{shopModuleId}/{System.Uri.EscapeDataString(orderNumber ?? string.Empty)}", EntityNames.Module, shopModuleId);
            using var response = await GetHttpClient().GetAsync(url);
            return await ReadAsync<OrderPaymentStatus>(response);
        }

        private static async Task<T> ReadAsync<T>(HttpResponseMessage response) where T : class
        {
            if (!response.IsSuccessStatusCode)
            {
                CheckoutError error = null;
                try { error = await response.Content.ReadFromJsonAsync<CheckoutError>(); }
                catch (JsonException) { throw new CheckoutException("ShippingUnavailable"); }
                catch (System.NotSupportedException) { throw new CheckoutException("ShippingUnavailable"); }
                throw new CheckoutException(error?.Code ?? "ShippingUnavailable");
            }
            return await response.Content.ReadFromJsonAsync<T>() ?? throw new CheckoutException("ShippingUnavailable");
        }
    }
}
