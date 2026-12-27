using System;
using System.IO;
using System.Threading.Tasks;
using GIBS.Module.Shop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GIBS.Module.Shop.Controllers
{
    [Route("api/gibsshop/stripe/webhook")]
    public class StripeWebhookController : ControllerBase
    {
        private const int MaxBodyBytes = 262144;
        private readonly StripeWebhookProcessor _processor;

        public StripeWebhookController(StripeWebhookProcessor processor)
        {
            _processor = processor;
        }

        [HttpPost("{backOfficeModuleId:int}")]
        [AllowAnonymous]
        [RequestSizeLimit(MaxBodyBytes)]
        public async Task<IActionResult> Receive(int backOfficeModuleId)
        {
            Response.Headers.CacheControl = "no-store";
            if (!Request.Headers.TryGetValue("Stripe-Signature", out var signature) || signature.Count != 1) return BadRequest();

            // Signature verification requires the exact raw bytes.
            using var buffer = new MemoryStream();
            var chunk = new byte[8192];
            int read;
            while ((read = await Request.Body.ReadAsync(chunk, HttpContext.RequestAborted)) > 0)
            {
                if (buffer.Length + read > MaxBodyBytes) return StatusCode(StatusCodes.Status413PayloadTooLarge);
                buffer.Write(chunk, 0, read);
            }

            var status = await _processor.HandleAsync(backOfficeModuleId, buffer.ToArray(), signature.ToString(), DateTimeOffset.UtcNow, HttpContext.RequestAborted);
            return status switch
            {
                StripeWebhookStatus.Accepted => Ok(),
                StripeWebhookStatus.BadRequest => BadRequest(),
                StripeWebhookStatus.NotFound => NotFound(),
                _ => StatusCode(StatusCodes.Status503ServiceUnavailable)
            };
        }
    }
}
