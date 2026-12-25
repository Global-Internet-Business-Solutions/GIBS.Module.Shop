namespace GIBS.Module.Shop.Models
{
    public static class ShopModuleSettings
    {
        public const string BackOfficeModuleId = "BackOfficeModuleId";
        public const string ShopDefinition = "GIBS.Module.Shop, GIBS.Module.Shop.Client.Oqtane";
        public const string BackOfficeDefinition = "GIBS.Module.BackOffice, GIBS.Module.Shop.Client.Oqtane";
        public static string CatalogApproval(int shopModuleId) => $"CatalogApproval_{shopModuleId}";
    }
}
