using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GIBS.Module.Shop.Models
{
    [Table("GIBSShop_StripeEvent")]
    public class StripeEvent
    {
        [Key]
        public int StripeEventId { get; set; }
        public int ModuleId { get; set; }
        [Required, StringLength(255)]
        public string EventId { get; set; }
        [Required, StringLength(100)]
        public string EventType { get; set; }
        public int? OrderId { get; set; }
        public DateTime ProcessedOn { get; set; }
        [StringLength(500)]
        public string Outcome { get; set; }
    }
}
