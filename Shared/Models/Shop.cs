using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Oqtane.Models;

namespace GIBS.Module.Shop.Models
{
    [Table("GIBSShop")]
    public class Shop : ModelBase
    {
        [Key]
        public int ShopId { get; set; }
        public int ModuleId { get; set; }
        public string Name { get; set; }
    }
}
