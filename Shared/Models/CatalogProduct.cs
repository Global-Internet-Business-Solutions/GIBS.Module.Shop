namespace GIBS.Module.Shop.Models
{
    public class CatalogProduct
    {
        public int ProductId { get; set; }
        public string Name { get; set; }
        public string ShortDescription { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public string ImageUrl { get; set; }
        public int SortOrder { get; set; }
        // The exact stock level is not exposed to the storefront.
        public bool InStock { get; set; }
    }
}
