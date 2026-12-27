using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GIBS.Module.Shop.Models;
using GIBS.Module.Shop.Repository;
using Oqtane.Enums;
using Oqtane.Infrastructure;
using Oqtane.Models;
using Oqtane.Repository;
using Oqtane.Shared;

namespace GIBS.Module.Shop.Services
{
    public enum StripeWebhookStatus
    {
        Accepted,
        BadRequest,
        NotFound,
        Unavailable
    }

    public class StripeWebhookProcessor
    {
        private static readonly string[] HandledEvents =
        {
            "checkout.session.completed", "checkout.session.async_payment_succeeded",
            "checkout.session.async_payment_failed", "checkout.session.expired"
        };

        private readonly IModuleRepository _modules;
        private readonly ISettingRepository _settings;
        private readonly IStripeApi _stripe;
        private readonly IOrderPaymentRepository _orders;
        private readonly ILogManager _logger;
        private readonly Alias _alias;

        public StripeWebhookProcessor(IModuleRepository modules, ISettingRepository settings, IStripeApi stripe, IOrderPaymentRepository orders,
            ITenantManager tenantManager, ILogManager logger)
        {
            _modules = modules;
            _settings = settings;
            _stripe = stripe;
            _orders = orders;
            _logger = logger;
            _alias = tenantManager.GetAlias();
        }

        public async Task<StripeWebhookStatus> HandleAsync(int backOfficeModuleId, byte[] body, string signatureHeader, DateTimeOffset now, CancellationToken token)
        {
            var module = _alias == null ? null : _modules.GetModule(backOfficeModuleId);
            if (module == null || module.IsDeleted || module.SiteId != _alias.SiteId || module.ModuleDefinitionName != ShopModuleSettings.BackOfficeDefinition)
            {
                return StripeWebhookStatus.NotFound;
            }

            var webhookSecret = ReadPrivate(backOfficeModuleId, ShopModuleSettings.StripeWebhookSecret);
            var secretKey = ReadPrivate(backOfficeModuleId, ShopModuleSettings.StripeSecretKey);
            if (webhookSecret == null || secretKey == null)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Other, "Stripe Webhook Received Without Configured Credentials {ModuleId}", backOfficeModuleId);
                return StripeWebhookStatus.Unavailable;
            }
            if (!StripeSignature.Verify(body, signatureHeader, webhookSecret, now))
            {
                _logger.Log(LogLevel.Warning, this, LogFunction.Security, "Stripe Webhook Signature Rejected {ModuleId}", backOfficeModuleId);
                return StripeWebhookStatus.BadRequest;
            }

            string eventId, eventType, sessionId;
            try
            {
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;
                eventId = root.GetProperty("id").GetString();
                eventType = root.GetProperty("type").GetString();
                if (string.IsNullOrEmpty(eventId) || eventId.Length > 255 || string.IsNullOrEmpty(eventType) || eventType.Length > 100) return StripeWebhookStatus.BadRequest;
                if (Array.IndexOf(HandledEvents, eventType) < 0) return StripeWebhookStatus.Accepted;
                var data = root.GetProperty("data").GetProperty("object");
                if (data.GetProperty("object").GetString() != "checkout.session") return StripeWebhookStatus.Accepted;
                sessionId = data.GetProperty("id").GetString();
                if (string.IsNullOrEmpty(sessionId) || sessionId.Length > 255) return StripeWebhookStatus.BadRequest;
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                return StripeWebhookStatus.BadRequest;
            }

            StripeCheckoutSession session;
            try
            {
                // The event only identifies the session; payment state is always read back from Stripe.
                session = await _stripe.GetCheckoutSessionAsync(secretKey, sessionId, token);
            }
            catch (StripeApiException ex) when (ex.StatusCode == 404)
            {
                return StripeWebhookStatus.Accepted;
            }
            catch (StripeApiException ex)
            {
                _logger.Log(LogLevel.Error, this, LogFunction.Other, "Stripe Session Retrieval Failed {ModuleId} {Status} {Code}", backOfficeModuleId, ex.StatusCode, ex.ErrorCode);
                return StripeWebhookStatus.Unavailable;
            }
            if (session.Id != sessionId) return StripeWebhookStatus.Unavailable;

            var outcome = _orders.ApplyStripeEvent(backOfficeModuleId, eventId, eventType, session);
            _logger.Log(LogLevel.Information, this, LogFunction.Update, "Stripe Event Processed {ModuleId} {OrderId} {Result}", backOfficeModuleId, outcome.OrderId, outcome.Result);
            return StripeWebhookStatus.Accepted;
        }

        private string ReadPrivate(int moduleId, string name)
        {
            var setting = _settings.GetSetting(EntityNames.Module, moduleId, name);
            return setting != null && setting.IsPrivate && !string.IsNullOrWhiteSpace(setting.SettingValue) ? setting.SettingValue.Trim() : null;
        }
    }
}
