using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Models;
using Oqtane.Security;
using Oqtane.Shared;
using GIBS.Module.Shop.Repository;

namespace GIBS.Module.Shop.Services
{
    public class ServerShopService : IShopService
    {
        private readonly IShopRepository _ShopRepository;
        private readonly IUserPermissions _userPermissions;
        private readonly ILogManager _logger;
        private readonly IHttpContextAccessor _accessor;
        private readonly Alias _alias;

        public ServerShopService(IShopRepository ShopRepository, IUserPermissions userPermissions, ITenantManager tenantManager, ILogManager logger, IHttpContextAccessor accessor)
        {
            _ShopRepository = ShopRepository;
            _userPermissions = userPermissions;
            _logger = logger;
            _accessor = accessor;
            _alias = tenantManager.GetAlias();
        }

        public Task<List<Models.Shop>> GetShopsAsync(int ModuleId)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, ModuleId, PermissionNames.View))
            {
                return Task.FromResult(_ShopRepository.GetShops(ModuleId).ToList());
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Shop Get Attempt {ModuleId}", ModuleId);
                return null;
            }
        }

        public Task<Models.Shop> GetShopAsync(int ShopId, int ModuleId)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, ModuleId, PermissionNames.View))
            {
                return Task.FromResult(_ShopRepository.GetShop(ShopId));
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Shop Get Attempt {ShopId} {ModuleId}", ShopId, ModuleId);
                return null;
            }
        }

        public Task<Models.Shop> AddShopAsync(Models.Shop Shop)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, Shop.ModuleId, PermissionNames.Edit))
            {
                Shop = _ShopRepository.AddShop(Shop);
                _logger.Log(LogLevel.Information, this, LogFunction.Create, "Shop Added {Shop}", Shop);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Shop Add Attempt {Shop}", Shop);
                Shop = null;
            }
            return Task.FromResult(Shop);
        }

        public Task<Models.Shop> UpdateShopAsync(Models.Shop Shop)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, Shop.ModuleId, PermissionNames.Edit))
            {
                Shop = _ShopRepository.UpdateShop(Shop);
                _logger.Log(LogLevel.Information, this, LogFunction.Update, "Shop Updated {Shop}", Shop);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Shop Update Attempt {Shop}", Shop);
                Shop = null;
            }
            return Task.FromResult(Shop);
        }

        public Task DeleteShopAsync(int ShopId, int ModuleId)
        {
            if (_userPermissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, ModuleId, PermissionNames.Edit))
            {
                _ShopRepository.DeleteShop(ShopId);
                _logger.Log(LogLevel.Information, this, LogFunction.Delete, "Shop Deleted {ShopId}", ShopId);
            }
            else
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Shop Delete Attempt {ShopId} {ModuleId}", ShopId, ModuleId);
            }
            return Task.CompletedTask;
        }
    }
}
