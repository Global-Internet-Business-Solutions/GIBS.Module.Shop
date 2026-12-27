using System;
using System.Linq;
using System.Threading.Tasks;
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
    public class ServerShopCredentialsService : IShopCredentialsService
    {
        private readonly ISettingRepository _settings;
        private readonly IModuleRepository _modules;
        private readonly IUserPermissions _permissions;
        private readonly IHttpContextAccessor _accessor;
        private readonly ISyncManager _sync;
        private readonly ILogManager _logger;
        private readonly Alias _alias;

        public ServerShopCredentialsService(ISettingRepository settings, IModuleRepository modules, IUserPermissions permissions,
            IHttpContextAccessor accessor, ITenantManager tenantManager, ISyncManager sync, ILogManager logger)
        {
            _settings = settings;
            _modules = modules;
            _permissions = permissions;
            _accessor = accessor;
            _alias = tenantManager.GetAlias();
            _sync = sync;
            _logger = logger;
        }

        public Task UpdateCredentialsAsync(int moduleId, ShopCredentials credentials)
        {
            var module = _modules.GetModule(moduleId);
            if (module == null || module.IsDeleted || module.SiteId != _alias.SiteId || module.ModuleDefinitionName != ShopModuleSettings.BackOfficeDefinition ||
                !_permissions.IsAuthorized(_accessor.HttpContext.User, _alias.SiteId, EntityNames.Module, moduleId, PermissionNames.Edit))
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Security, "Unauthorized Shop Credentials Update Attempt {ModuleId}", moduleId);
                throw new UnauthorizedAccessException();
            }

            ArgumentNullException.ThrowIfNull(credentials);
            Validate(credentials.StripeSecretKey);
            Validate(credentials.StripeWebhookSecret);
            Validate(credentials.ShippoApiToken);
            Update(moduleId, ShopModuleSettings.StripeSecretKey, credentials.StripeSecretKey);
            Update(moduleId, ShopModuleSettings.StripeWebhookSecret, credentials.StripeWebhookSecret);
            Update(moduleId, ShopModuleSettings.ShippoApiToken, credentials.ShippoApiToken);
            return Task.CompletedTask;
        }

        private static void Validate(string value)
        {
            if (value != null && (value.Length > 512 || value.Any(char.IsWhiteSpace) || value.Any(char.IsControl)))
            {
                throw new ArgumentException("Invalid credential value.");
            }
        }

        private void Update(int moduleId, string name, string value)
        {
            if (value == null)
            {
                return;
            }
            var setting = _settings.GetSetting(EntityNames.Module, moduleId, name);
            if (value.Length == 0)
            {
                if (setting != null)
                {
                    _settings.DeleteSetting(EntityNames.Module, setting.SettingId);
                    _sync.AddSyncEvent(_alias, EntityNames.Module + "Setting", setting.SettingId, SyncEventActions.Delete);
                    _sync.AddSyncEvent(_alias, EntityNames.Site, _alias.SiteId, SyncEventActions.Refresh);
                }
                return;
            }
            string action;
            if (setting == null)
            {
                setting = _settings.AddSetting(new Setting { EntityName = EntityNames.Module, EntityId = moduleId, SettingName = name, SettingValue = value, IsPrivate = true });
                action = SyncEventActions.Create;
            }
            else if (setting.SettingValue != value || !setting.IsPrivate)
            {
                setting.SettingValue = value;
                setting.IsPrivate = true;
                setting = _settings.UpdateSetting(setting);
                action = SyncEventActions.Update;
            }
            else
            {
                return;
            }
            _sync.AddSyncEvent(_alias, EntityNames.Module + "Setting", setting.SettingId, action);
            _sync.AddSyncEvent(_alias, EntityNames.Site, _alias.SiteId, SyncEventActions.Refresh);
        }
    }
}
