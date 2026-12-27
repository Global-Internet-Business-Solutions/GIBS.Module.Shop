using System;
using GIBS.Module.Shop.Models;
using Microsoft.AspNetCore.Http;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Models;
using Oqtane.Repository;
using Oqtane.Security;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Services
{
    internal static class CatalogAccess
    {
        public static int Resolve(int shopModuleId, Alias alias, IModuleRepository modules, ISettingRepository settings,
            IUserPermissions permissions, IHttpContextAccessor accessor, ILogManager logger)
        {
            var shop = modules.GetModule(shopModuleId);
            if (shop == null || shop.IsDeleted || shop.SiteId != alias.SiteId || shop.ModuleDefinitionName != ShopModuleSettings.ShopDefinition ||
                !permissions.IsAuthorized(accessor.HttpContext.User, alias.SiteId, EntityNames.Module, shopModuleId, PermissionNames.View))
            {
                logger.Log(LogLevel.Error, typeof(CatalogAccess), LogFunction.Security, "Unauthorized Catalog Access Attempt {ModuleId}", shopModuleId);
                throw new UnauthorizedAccessException();
            }
            var selected = settings.GetSetting(EntityNames.Module, shopModuleId, ShopModuleSettings.BackOfficeModuleId);
            if (!int.TryParse(selected?.SettingValue, out var backOfficeModuleId) || backOfficeModuleId <= 0)
            {
                throw new CatalogNotConfiguredException("The Shop has no BackOffice selected.");
            }
            var backOffice = modules.GetModule(backOfficeModuleId);
            if (backOffice == null || backOffice.IsDeleted || backOffice.SiteId != shop.SiteId || backOffice.ModuleDefinitionName != ShopModuleSettings.BackOfficeDefinition)
            {
                throw new CatalogNotConfiguredException("The selected BackOffice is unavailable.");
            }
            var approval = settings.GetSetting(EntityNames.Module, backOfficeModuleId, ShopModuleSettings.CatalogApproval(shopModuleId));
            if (approval?.SettingValue != "true")
            {
                throw new CatalogNotConfiguredException("The BackOffice has not approved this Shop.");
            }
            return backOfficeModuleId;
        }
    }
}
