using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Oqtane.Models;

namespace GIBS.Module.Shop.Models
{
    [Table("GIBSShop_OrderItem")]
    public class OrderItem : ModelBase
    {
        [Key]
        public int OrderItemId { get; set; }
        public int OrderId { get; set; }
        public int? ProductId { get; set; }
        [Required, StringLength(200)]
        public string ProductName { get; set; }
        public decimal UnitPrice { get; set; }
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }
        public decimal LineTotal { get; set; }
    }
}
