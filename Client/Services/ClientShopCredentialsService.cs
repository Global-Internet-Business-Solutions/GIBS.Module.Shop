using System;
using System.Net.Http;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;
using Oqtane.Services;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Services
{
    public class ClientShopCredentialsService : ServiceBase, IShopCredentialsService
    {
        public ClientShopCredentialsService(HttpClient http, SiteState siteState) : base(http, siteState) { }

        public async Task UpdateCredentialsAsync(int moduleId, ShopCredentials credentials)
        {
            var url = CreateAuthorizationPolicyUrl($"{CreateApiUrl("ShopCredentials")}/{moduleId}", EntityNames.Module, moduleId);
            if (!await PutJsonAsync<ShopCredentials, bool>(url, credentials))
            {
                throw new InvalidOperationException("Credentials could not be saved.");
            }
        }

    }
}
