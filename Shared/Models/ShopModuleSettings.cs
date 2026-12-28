namespace GIBS.Module.Shop.Models
{
    public static class ShopModuleSettings
    {
        public const string BackOfficeModuleId = "BackOfficeModuleId";
        public const string StripeSecretKey = "StripeSecretKey";
        public const string StripeWebhookSecret = "StripeWebhookSecret";
        public const string ShippoApiToken = "ShippoApiToken";
        public const string EnableUpsRates = "EnableUpsRates";
        public const string EnableUspsRates = "EnableUspsRates";
        public const string EnableOtherCarrierRates = "EnableOtherCarrierRates";
        public const string AdditionalShippingCarriers = "AdditionalShippingCarriers";
        public const string BoxLengthInches = "BoxLengthInches";
        public const string BoxWidthInches = "BoxWidthInches";
        public const string BoxHeightInches = "BoxHeightInches";
        public const string BoxWeightOunces = "BoxWeightOunces";
        public const string ShipFromName = "ShipFromName";
        public const string ShipFromCompany = "ShipFromCompany";
        public const string ShipFromStreet1 = "ShipFromStreet1";
        public const string ShipFromStreet2 = "ShipFromStreet2";
        public const string ShipFromCity = "ShipFromCity";
        public const string ShipFromState = "ShipFromState";
        public const string ShipFromZip = "ShipFromZip";
        public const string ShipFromCountry = "ShipFromCountry";
        public const string TaxLabel = "TaxLabel";
        public const string TaxPercentage = "TaxPercentage";
        public const string NotificationEmail = "NotificationEmail";
        public const string ShopDefinition = "GIBS.Module.Shop, GIBS.Module.Shop.Client.Oqtane";
        public const string BackOfficeDefinition = "GIBS.Module.BackOffice, GIBS.Module.Shop.Client.Oqtane";
        public static string CatalogApproval(int shopModuleId) => $"CatalogApproval_{shopModuleId}";
    }
}
