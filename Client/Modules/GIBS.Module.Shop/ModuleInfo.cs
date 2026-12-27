using Oqtane.Models;
using Oqtane.Modules;

namespace GIBS.Module.Shop
{
    public class ModuleInfo : IModule
    {
        public ModuleDefinition ModuleDefinition => new ModuleDefinition
        {
            Name = "Shop",
            Description = "Simple shopping cart",
            Version = "1.0.3",
            ReleaseVersions = "1.0.0,1.0.1,1.0.2,1.0.3",
            Dependencies = "GIBS.Module.Shop.Shared.Oqtane",
            PackageName = "GIBS.Module.Shop" 
        };
    }
}
