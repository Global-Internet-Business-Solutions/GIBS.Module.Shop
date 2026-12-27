using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GIBS.Module.Shop.Services
{
    public interface IProductService
    {
        Task<List<Models.CatalogProduct>> GetCatalogAsync(int shopModuleId);

        Task ApproveCatalogAsync(int shopModuleId, int backOfficeModuleId);

        Task<List<Models.Product>> GetProductsAsync(int ModuleId);

        Task<Models.Product> GetProductAsync(int ProductId, int ModuleId);

        Task<Models.Product> AddProductAsync(Models.Product Product);

        Task<Models.Product> UpdateProductAsync(Models.Product Product);

        Task DeleteProductAsync(int ProductId, int ModuleId);
    }

    public sealed class CatalogNotConfiguredException : InvalidOperationException
    {
        public const string ErrorCode = "CatalogNotConfigured";
        public CatalogNotConfiguredException(string message = "The Shop catalog is not configured.") : base(message) { }
    }
}
