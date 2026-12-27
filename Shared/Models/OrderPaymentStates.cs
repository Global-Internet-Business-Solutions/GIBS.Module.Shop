namespace GIBS.Module.Shop.Models
{
    // Payment state is written only by verified payment processing; Status can also be edited manually.
    public static class OrderPaymentStates
    {
        public const string None = "None";
        public const string Pending = "Pending";
        public const string Paid = "Paid";
        public const string Failed = "Failed";
        public const string Expired = "Expired";
    }
}
