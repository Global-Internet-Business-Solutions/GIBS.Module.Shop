using System;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;

namespace GIBS.Module.Shop.Services
{
    public interface ICheckoutService
    {
        Task<CheckoutQuote> GetQuoteAsync(int shopModuleId, CheckoutQuoteRequest request);
        Task<CheckoutPaymentSession> CreatePaymentSessionAsync(int shopModuleId, CheckoutPaymentRequest request);
        Task<OrderPaymentStatus> GetPaymentStatusAsync(int shopModuleId, string orderNumber);
    }

    public class CheckoutException : Exception
    {
        public string Code { get; }
        public CheckoutException(string code) : base(code) => Code = code;
    }
}
