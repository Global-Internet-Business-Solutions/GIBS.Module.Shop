using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Oqtane.Models;

namespace GIBS.Module.Shop.Models
{
    [Table("GIBSShop_Product")]
    public class Product : ModelBase
    {
        [Key]
        public int ProductId { get; set; }
        public int ModuleId { get; set; }
        [StringLength(50)]
        public string Sku { get; set; }
        [Required, StringLength(200)]
        public string Name { get; set; }
        [StringLength(500)]
        public string ShortDescription { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        [StringLength(500)]
        public string ImageUrl { get; set; }
        [Range(0, int.MaxValue)]
        public int WeightOunces { get; set; }
        [Range(0, int.MaxValue)]
        public int Inventory { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
    }
}
