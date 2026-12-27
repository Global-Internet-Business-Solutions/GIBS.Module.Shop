using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Oqtane.Models;

namespace GIBS.Module.Shop.Models
{
    [Table("GIBSShop_Order")]
    public class Order : ModelBase
    {
        [Key]
        public int OrderId { get; set; }
        public int ModuleId { get; set; }
        [Required, StringLength(50)]
        public string OrderNumber { get; set; }
        public int? UserId { get; set; }
        [Required, StringLength(256)]
        public string CustomerEmail { get; set; }
        [StringLength(200)]
        public string CustomerName { get; set; }
        public string ShippingAddress { get; set; }
        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal ShippingAmount { get; set; }
        public decimal TotalAmount { get; set; }
        [Required, StringLength(50)]
        public string Status { get; set; }
        [StringLength(200)]
        public string PaymentReference { get; set; }
        [Required, StringLength(30)]
        public string PaymentState { get; set; } = OrderPaymentStates.None;
        [StringLength(255)]
        public string StripeSessionId { get; set; }
        [StringLength(100)]
        public string ShippingCarrier { get; set; }
        [StringLength(100)]
        public string ShippingService { get; set; }
        public DateTime? PaidOn { get; set; }
        [StringLength(500)]
        public string ReviewReason { get; set; }
    }
}
