using System;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;
using GIBS.Module.Shop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Oqtane.Controllers;
using Oqtane.Infrastructure;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Controllers
{
    [Route(ControllerRoutes.ApiRoute)]
    public class CheckoutController : ModuleControllerBase
    {
        private readonly ICheckoutService _checkout;

        public CheckoutController(ICheckoutService checkout, ILogManager logger, IHttpContextAccessor accessor) : base(logger, accessor)
        {
            _checkout = checkout;
        }

        [HttpPost("quote/{moduleId}")]
        [Authorize(Policy = PolicyNames.ViewModule)]
        [RequestSizeLimit(32768)]
        public Task<ActionResult<CheckoutQuote>> Quote(int moduleId, [FromBody] CheckoutQuoteRequest request) =>
            Run(moduleId, () => _checkout.GetQuoteAsync(moduleId, request));

        [HttpPost("payment/{moduleId}")]
        [Authorize(Policy = PolicyNames.ViewModule)]
        [RequestSizeLimit(65536)]
        public Task<ActionResult<CheckoutPaymentSession>> Payment(int moduleId, [FromBody] CheckoutPaymentRequest request) =>
            Run(moduleId, () => _checkout.CreatePaymentSessionAsync(moduleId, request));

        [HttpGet("status/{moduleId}/{orderNumber}")]
        [Authorize(Policy = PolicyNames.ViewModule)]
        public Task<ActionResult<OrderPaymentStatus>> Status(int moduleId, string orderNumber) =>
            Run(moduleId, () => _checkout.GetPaymentStatusAsync(moduleId, orderNumber));

        private async Task<ActionResult<T>> Run<T>(int moduleId, Func<Task<T>> action)
        {
            Response.Headers.CacheControl = "no-store";
            if (!IsAuthorizedEntityId(EntityNames.Module, moduleId)) return Forbid();
            try
            {
                return Ok(await action());
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (CheckoutException ex)
            {
                var status = ex.Code switch
                {
                    "InvalidAddress" or "InvalidCart" or "InvalidReturn" => StatusCodes.Status400BadRequest,
                    "NotFound" => StatusCodes.Status404NotFound,
                    "Unavailable" or "NotConfigured" or "PaymentNotConfigured" or "QuoteChanged" => StatusCodes.Status409Conflict,
                    "NoRates" => StatusCodes.Status422UnprocessableEntity,
                    "RateLimited" => StatusCodes.Status429TooManyRequests,
                    _ => StatusCodes.Status503ServiceUnavailable
                };
                return StatusCode(status, new CheckoutError { Code = ex.Code });
            }
        }
    }
}
