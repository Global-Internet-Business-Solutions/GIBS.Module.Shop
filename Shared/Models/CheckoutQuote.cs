using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace GIBS.Module.Shop.Models
{
    public class CheckoutAddress
    {
        [Required, StringLength(254), EmailAddress]
        public string Email { get; set; } = string.Empty;
        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;
        [Required, StringLength(100)]
        public string Street1 { get; set; } = string.Empty;
        [StringLength(100)]
        public string Street2 { get; set; } = string.Empty;
        [Required, StringLength(100)]
        public string City { get; set; } = string.Empty;
        [Required, StringLength(2)]
        public string State { get; set; } = string.Empty;
        [Required, RegularExpression(@"^[0-9]{5}(-[0-9]{4})?$")]
        public string Zip { get; set; } = string.Empty;
    }

    public class CheckoutItem
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    public class CheckoutQuoteRequest
    {
        public CheckoutAddress Address { get; set; }
        public List<CheckoutItem> Items { get; set; }
    }

    public class CheckoutLine
    {
        public int ProductId { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class ShippingRate
    {
        public string Id { get; set; }
        public string Carrier { get; set; }
        public string Service { get; set; }
        public decimal Amount { get; set; }
        public int? EstimatedDays { get; set; }
    }

    public class CheckoutQuote
    {
        public List<CheckoutLine> Lines { get; set; }
        public decimal Subtotal { get; set; }
        public string TaxLabel { get; set; }
        public decimal TaxPercentage { get; set; }
        public decimal TaxAmount { get; set; }
        public List<ShippingRate> Rates { get; set; }
    }

    public class CheckoutPaymentRequest
    {
        public CheckoutAddress Address { get; set; }
        public List<CheckoutItem> Items { get; set; }
        public CheckoutQuote Quote { get; set; }
        public string SelectedRateId { get; set; }
        public string ReturnPath { get; set; }
    }

    public class CheckoutPaymentSession
    {
        public string OrderNumber { get; set; }
        public string Url { get; set; }
    }

    public class OrderPaymentStatus
    {
        public string OrderNumber { get; set; }
        public string PaymentState { get; set; }
    }

    public class CheckoutError
    {
        public string Code { get; set; }
    }
}
