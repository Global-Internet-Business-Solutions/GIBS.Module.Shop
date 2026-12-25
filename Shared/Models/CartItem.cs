using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Oqtane.Models;

namespace GIBS.Module.Shop.Models
{
    [Table("GIBSShop_CartItem")]
    public class CartItem : ModelBase
    {
        [Key]
        public int CartItemId { get; set; }
        public int ModuleId { get; set; }
        [StringLength(64)]
        public string CartToken { get; set; }
        public int? UserId { get; set; }
        public int ProductId { get; set; }
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }
    }
}
