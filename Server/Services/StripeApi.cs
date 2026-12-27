using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GIBS.Module.Shop.Services
{
    public class StripeCheckoutSession
    {
        public string Id { get; set; }
        public string Url { get; set; }
        public string Status { get; set; }
        public string PaymentStatus { get; set; }
        public string PaymentIntentId { get; set; }
        public string ClientReferenceId { get; set; }
        public string Currency { get; set; }
        public long AmountSubtotal { get; set; }
        public long AmountTotal { get; set; }
        public long AmountTax { get; set; }
        public long AmountShipping { get; set; }
    }

    public class StripeApiException : Exception
    {
        public int StatusCode { get; }
        public string ErrorCode { get; }
        public string ErrorType { get; }
        public string ErrorParam { get; }
        public string ErrorMessage { get; }
        public StripeApiException(int statusCode, string errorCode, string errorType = null, string errorParam = null, string errorMessage = null) : base($"Stripe API error {statusCode} {errorCode}")
        {
            StatusCode = statusCode;
            ErrorCode = errorCode;
            ErrorType = errorType;
            ErrorParam = errorParam;
            ErrorMessage = errorMessage;
        }
    }

    public interface IStripeApi
    {
        Task<string> CreateCustomerAsync(string secretKey, IReadOnlyList<KeyValuePair<string, string>> form, string idempotencyKey, CancellationToken token);
        Task<StripeCheckoutSession> CreateCheckoutSessionAsync(string secretKey, IReadOnlyList<KeyValuePair<string, string>> form, string idempotencyKey, CancellationToken token);
        Task<StripeCheckoutSession> GetCheckoutSessionAsync(string secretKey, string sessionId, CancellationToken token);
    }

    public class StripeApi : IStripeApi
    {
        public const string HttpClientName = "GIBS.Shop.Stripe";
        // Pinned so request and response shapes do not depend on the account's default API version.
        public const string ApiVersion = "2025-09-30.clover";
        private readonly IHttpClientFactory _httpClients;

        public StripeApi(IHttpClientFactory httpClients)
        {
            _httpClients = httpClients;
        }

        public async Task<string> CreateCustomerAsync(string secretKey, IReadOnlyList<KeyValuePair<string, string>> form, string idempotencyKey, CancellationToken token)
        {
            using var document = await SendAsync(secretKey, HttpMethod.Post, "v1/customers", form, idempotencyKey, token);
            return RequiredString(document.RootElement, "id");
        }

        public async Task<StripeCheckoutSession> CreateCheckoutSessionAsync(string secretKey, IReadOnlyList<KeyValuePair<string, string>> form, string idempotencyKey, CancellationToken token)
        {
            using var document = await SendAsync(secretKey, HttpMethod.Post, "v1/checkout/sessions", form, idempotencyKey, token);
            return ParseSession(document.RootElement);
        }

        public async Task<StripeCheckoutSession> GetCheckoutSessionAsync(string secretKey, string sessionId, CancellationToken token)
        {
            using var document = await SendAsync(secretKey, HttpMethod.Get, "v1/checkout/sessions/" + Uri.EscapeDataString(sessionId), null, null, token);
            return ParseSession(document.RootElement);
        }

        private async Task<JsonDocument> SendAsync(string secretKey, HttpMethod method, string path, IReadOnlyList<KeyValuePair<string, string>> form, string idempotencyKey, CancellationToken token)
        {
            using var message = new HttpRequestMessage(method, path);
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);
            message.Headers.Add("Stripe-Version", ApiVersion);
            if (idempotencyKey != null) message.Headers.Add("Idempotency-Key", idempotencyKey);
            if (form != null) message.Content = new FormUrlEncodedContent(form);
            try
            {
                using var response = await _httpClients.CreateClient(HttpClientName).SendAsync(message, HttpCompletionOption.ResponseHeadersRead, token);
                await using var stream = await response.Content.ReadAsStreamAsync(token);
                JsonDocument document;
                try { document = await JsonDocument.ParseAsync(stream, cancellationToken: token); }
                catch (JsonException) { throw new StripeApiException((int)response.StatusCode, "invalid_response"); }
                if (!response.IsSuccessStatusCode)
                {
                    string code = null, type = null, param = null, text = null;
                    if (document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
                    {
                        code = OptionalString(error, "code");
                        type = OptionalString(error, "type");
                        param = OptionalString(error, "param");
                        text = OptionalString(error, "message");
                    }
                    document.Dispose();
                    // Stripe error messages describe the request problem; they never include API keys.
                    throw new StripeApiException((int)response.StatusCode, code ?? "unknown", type, param, text is { Length: > 300 } ? text[..300] : text);
                }
                return document;
            }
            catch (HttpRequestException) { throw new StripeApiException(0, "network_error"); }
            catch (TaskCanceledException) when (!token.IsCancellationRequested) { throw new StripeApiException(0, "timeout"); }
        }

        private static StripeCheckoutSession ParseSession(JsonElement root)
        {
            if (root.ValueKind != JsonValueKind.Object || OptionalString(root, "object") != "checkout.session")
            {
                throw new StripeApiException(0, "invalid_response");
            }
            var session = new StripeCheckoutSession
            {
                Id = RequiredString(root, "id"),
                Url = OptionalString(root, "url"),
                Status = OptionalString(root, "status"),
                PaymentStatus = OptionalString(root, "payment_status"),
                PaymentIntentId = OptionalString(root, "payment_intent"),
                ClientReferenceId = OptionalString(root, "client_reference_id"),
                Currency = OptionalString(root, "currency"),
                AmountSubtotal = OptionalLong(root, "amount_subtotal"),
                AmountTotal = OptionalLong(root, "amount_total")
            };
            if (root.TryGetProperty("total_details", out var details) && details.ValueKind == JsonValueKind.Object)
            {
                session.AmountTax = OptionalLong(details, "amount_tax");
                session.AmountShipping = OptionalLong(details, "amount_shipping");
            }
            return session;
        }

        private static string RequiredString(JsonElement element, string name) =>
            OptionalString(element, name) is { Length: > 0 } value ? value : throw new StripeApiException(0, "invalid_response");

        private static string OptionalString(JsonElement element, string name) =>
            element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

        private static long OptionalLong(JsonElement element, string name) =>
            element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number) ? number : 0;
    }
}
