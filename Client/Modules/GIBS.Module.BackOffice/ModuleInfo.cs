using Oqtane.Models;
using Oqtane.Modules;

namespace GIBS.Module.BackOffice
{
    public class ModuleInfo : IModule
    {
        public ModuleDefinition ModuleDefinition => new ModuleDefinition
        {
            Name = "Shop BackOffice",
            Description = "Simple shopping cart",
            Version = "1.0.0",
            ServerManagerType = "GIBS.Module.Shop.Manager.ShopManager, GIBS.Module.Shop.Server.Oqtane",
            ReleaseVersions = "1.0.0",
            Dependencies = "GIBS.Module.Shop.Shared.Oqtane",
            PackageName = "GIBS.Module.Shop" 
        };
    }
}
