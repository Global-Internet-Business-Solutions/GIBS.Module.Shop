using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Oqtane.Services;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Services
{

    public class ClientProductService : ServiceBase, IProductService
    {
        public ClientProductService(HttpClient http, SiteState siteState) : base(http, siteState) { }

        private string Apiurl => CreateApiUrl("Product");

        public async Task<List<Models.CatalogProduct>> GetCatalogAsync(int shopModuleId)
        {
            var url = CreateAuthorizationPolicyUrl($"{Apiurl}/catalog/{shopModuleId}", EntityNames.Module, shopModuleId);
            using var response = await GetHttpClient().GetAsync(url);
            if (response.StatusCode == HttpStatusCode.Conflict &&
                string.Equals(response.Content.Headers.ContentType?.MediaType, "application/json", StringComparison.OrdinalIgnoreCase))
            {
                using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                if (document.RootElement.ValueKind == JsonValueKind.Object &&
                    document.RootElement.TryGetProperty("code", out var code) && code.ValueKind == JsonValueKind.String &&
                    code.GetString() == CatalogNotConfiguredException.ErrorCode)
                {
                    throw new CatalogNotConfiguredException();
                }
            }
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<List<Models.CatalogProduct>>()
                ?? throw new InvalidOperationException("Catalog could not be loaded.");
        }

        public async Task ApproveCatalogAsync(int shopModuleId, int backOfficeModuleId)
        {
            var url = CreateAuthorizationPolicyUrl($"{Apiurl}/catalog/{shopModuleId}/{backOfficeModuleId}", EntityNames.Module, shopModuleId);
            if (!await PutJsonAsync<int, bool>(url, backOfficeModuleId))
            {
                throw new InvalidOperationException("Catalog approval failed.");
            }
        }

        public async Task<List<Models.Product>> GetProductsAsync(int ModuleId)
        {
            List<Models.Product> Products = await GetJsonAsync<List<Models.Product>>(CreateAuthorizationPolicyUrl($"{Apiurl}?moduleid={ModuleId}", EntityNames.Module, ModuleId))
                ?? throw new InvalidOperationException("Products could not be loaded.");
            return Products.OrderBy(item => item.Name).ToList();
        }

        public async Task<Models.Product> GetProductAsync(int ProductId, int ModuleId)
        {
            return await GetJsonAsync<Models.Product>(CreateAuthorizationPolicyUrl($"{Apiurl}/{ProductId}/{ModuleId}", EntityNames.Module, ModuleId));
        }

        public async Task<Models.Product> AddProductAsync(Models.Product Product)
        {
            return await PostJsonAsync<Models.Product>(CreateAuthorizationPolicyUrl($"{Apiurl}", EntityNames.Module, Product.ModuleId), Product);
        }

        public async Task<Models.Product> UpdateProductAsync(Models.Product Product)
        {
            return await PutJsonAsync<Models.Product>(CreateAuthorizationPolicyUrl($"{Apiurl}/{Product.ProductId}", EntityNames.Module, Product.ModuleId), Product);
        }

        public async Task DeleteProductAsync(int ProductId, int ModuleId)
        {
            await DeleteAsync(CreateAuthorizationPolicyUrl($"{Apiurl}/{ProductId}/{ModuleId}", EntityNames.Module, ModuleId));
        }
    }
}
