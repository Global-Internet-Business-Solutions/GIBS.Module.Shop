using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Models;
using Oqtane.Security;
using Oqtane.Shared;
using Oqtane.Repository;
using GIBS.Module.Shop.Models;
using GIBS.Module.Shop.Repository;

namespace GIBS.Module.Shop.Services
{
    public class ServerProductService : IProductService
    {
        private readonly IProductRepository _productRepository;
        private readonly IUserPermissions _userPermissions;
        private readonly ILogManager _logger;
        private readonly IHttpContextAccessor _accessor;
        private readonly Alias _alias;
        private readonly IModuleRepository _modules;
        private readonly ISettingRepository _settings;

        public ServerProductService(IProductRepository productRepository, IUserPermissions userPermissions, ITenantManager tenantManager, ILogManager logger, IHttpContextAccessor accessor, IModuleRepository modules, ISettingRepository settings)
        {
            _productRepository = productRepository;
            _userPermissions = userPermissions;
            _logger = logger;
            _accessor = accessor;
            _alias = tenantManager.GetAlias();
            _modules = modules;
            _settings = settings;
        }

        public Task<List<CatalogProduct>> GetCatalogAsync(int shopModuleId)
        {
            var shop = _modules.GetModule(shopModuleId);
            if (shop == null || shop.SiteId != _alias.SiteId || shop.ModuleDefinitionName != ShopModuleSettings.ShopDefinition ||
                !_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, shopModuleId, PermissionNames.View))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Catalog Access Attempt {ModuleId}", shopModuleId);
                throw new UnauthorizedAccessException();
            }

            var setting = _settings.GetSetting(EntityNames.Module, shopModuleId, ShopModuleSettings.BackOfficeModuleId);
            if (!int.TryParse(setting?.SettingValue, out var backOfficeModuleId) || backOfficeModuleId <= 0)
            {
                throw new InvalidOperationException("The Shop has no BackOffice selected.");
            }
            var backOffice = _modules.GetModule(backOfficeModuleId);
            if (backOffice == null || backOffice.SiteId != shop.SiteId || backOffice.ModuleDefinitionName != ShopModuleSettings.BackOfficeDefinition)
            {
                throw new InvalidOperationException("The selected BackOffice is unavailable.");
            }

            var approval = _settings.GetSetting(EntityNames.Module, backOfficeModuleId, ShopModuleSettings.CatalogApproval(shopModuleId));
            if (approval?.SettingValue != "true")
            {
                throw new InvalidOperationException("The BackOffice has not approved this Shop.");
            }

            var products = _productRepository.GetActiveProducts(backOfficeModuleId).Select(product => new CatalogProduct
            {
                ProductId = product.ProductId,
                Name = product.Name,
                ShortDescription = product.ShortDescription,
                Description = product.Description,
                Price = product.Price,
                ImageUrl = product.ImageUrl,
                SortOrder = product.SortOrder
            }).ToList();
            return Task.FromResult(products);
        }

        public Task ApproveCatalogAsync(int shopModuleId, int backOfficeModuleId)
        {
            var shop = _modules.GetModule(shopModuleId);
            var backOffice = _modules.GetModule(backOfficeModuleId);
            if (shop == null || backOffice == null || shop.SiteId != _alias.SiteId || backOffice.SiteId != _alias.SiteId ||
                shop.ModuleDefinitionName != ShopModuleSettings.ShopDefinition || backOffice.ModuleDefinitionName != ShopModuleSettings.BackOfficeDefinition ||
                !_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, shopModuleId, PermissionNames.Edit) ||
                !_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, backOfficeModuleId, PermissionNames.Edit))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Catalog Approval Attempt {ShopModuleId} {BackOfficeModuleId}", shopModuleId, backOfficeModuleId);
                throw new UnauthorizedAccessException();
            }

            var name = ShopModuleSettings.CatalogApproval(shopModuleId);
            var approval = _settings.GetSetting(EntityNames.Module, backOfficeModuleId, name);
            if (approval == null)
            {
                _settings.AddSetting(new Setting { EntityName = EntityNames.Module, EntityId = backOfficeModuleId, SettingName = name, SettingValue = "true", IsPrivate = true });
            }
            else if (approval.SettingValue != "true" || !approval.IsPrivate)
            {
                approval.SettingValue = "true";
                approval.IsPrivate = true;
                _settings.UpdateSetting(approval);
            }
            return Task.CompletedTask;
        }

        public Task<List<Models.Product>> GetProductsAsync(int ModuleId)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, ModuleId, PermissionNames.View))
            {
                return Task.FromResult(_productRepository.GetProducts(ModuleId).ToList());
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Product Get Attempt {ModuleId}", ModuleId);
                throw new UnauthorizedAccessException();
            }
        }

        public Task<Models.Product> GetProductAsync(int ProductId, int ModuleId)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, ModuleId, PermissionNames.View))
            {
                var product = _productRepository.GetProduct(ProductId);
                if (product == null || product.ModuleId == ModuleId)
                {
                    return Task.FromResult(product);
                }
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Product Does Not Belong To Module {ProductId} {ModuleId}", ProductId, ModuleId);
                return Task.FromResult<Models.Product>(null);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Product Get Attempt {ProductId} {ModuleId}", ProductId, ModuleId);
                return Task.FromResult<Models.Product>(null);
            }
        }

        public Task<Models.Product> AddProductAsync(Models.Product Product)
        {
            ArgumentNullException.ThrowIfNull(Product);
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, Product.ModuleId, PermissionNames.Edit))
            {
                ValidateProduct(Product);
                if (Product.ProductId != 0)
                {
                    throw new ArgumentException("A new product cannot already have an ID.");
                }
                Product = _productRepository.AddProduct(Product);
                _logger.Log(LogLevel.Information, this, LogFunction.Create, "Product Added {Product}", Product);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Product Add Attempt {Product}", Product);
                Product = null;
            }
            return Task.FromResult(Product);
        }

        public Task<Models.Product> UpdateProductAsync(Models.Product Product)
        {
            ArgumentNullException.ThrowIfNull(Product);
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, Product.ModuleId, PermissionNames.Edit))
            {
                var existing = _productRepository.GetProduct(Product.ProductId);
                if (existing == null || existing.ModuleId != Product.ModuleId)
                {
                    _logger.Log(LogLevel.Error, this, LogFunction.Security, "Product Does Not Belong To Module {ProductId} {ModuleId}", Product.ProductId, Product.ModuleId);
                    return Task.FromResult<Models.Product>(null);
                }
                ValidateProduct(Product);
                existing.Sku = Product.Sku;
                existing.Name = Product.Name;
                existing.ShortDescription = Product.ShortDescription;
                existing.Description = Product.Description;
                existing.Price = Product.Price;
                existing.ImageUrl = Product.ImageUrl;
                existing.IsActive = Product.IsActive;
                existing.SortOrder = Product.SortOrder;
                Product = _productRepository.UpdateProduct(existing);
                _logger.Log(LogLevel.Information, this, LogFunction.Update, "Product Updated {Product}", Product);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Product Update Attempt {Product}", Product);
                Product = null;
            }
            return Task.FromResult(Product);
        }

        private static void ValidateProduct(Models.Product product)
        {
            if (string.IsNullOrWhiteSpace(product.Name) || product.Name.Length > 200 ||
                product.Sku?.Length > 50 || product.ShortDescription?.Length > 500 || product.ImageUrl?.Length > 500 ||
                product.Price < 0 || product.Price > 9999999999999999.99m ||
                decimal.Round(product.Price, 2) != product.Price)
            {
                throw new ArgumentException("Invalid product data.");
            }
        }

        public Task DeleteProductAsync(int ProductId, int ModuleId)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, ModuleId, PermissionNames.Edit)
                && _productRepository.GetProduct(ProductId)?.ModuleId == ModuleId)
            {
                _productRepository.DeleteProduct(ProductId);
                _logger.Log(LogLevel.Information, this, LogFunction.Delete, "Product Deleted {ProductId}", ProductId);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Product Delete Attempt {ProductId} {ModuleId}", ProductId, ModuleId);
            }
            return Task.CompletedTask;
        }
    }
}
