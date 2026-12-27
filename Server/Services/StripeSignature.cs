using System;
using System.Security.Cryptography;
using System.Text;

namespace GIBS.Module.Shop.Services
{
    public static class StripeSignature
    {
        public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

        // Verifies the Stripe-Signature header (t=timestamp,v1=hex HMAC-SHA256 of "timestamp.payload") against the raw request body.
        public static bool Verify(byte[] payload, string header, string secret, DateTimeOffset now)
        {
            if (payload == null || string.IsNullOrEmpty(header) || string.IsNullOrEmpty(secret) || header.Length > 1024) return false;
            long timestamp = 0;
            var hasTimestamp = false;
            var signatures = new System.Collections.Generic.List<byte[]>();
            foreach (var part in header.Split(','))
            {
                var separator = part.IndexOf('=');
                if (separator <= 0) continue;
                var key = part[..separator].Trim();
                var value = part[(separator + 1)..].Trim();
                if (key == "t" && long.TryParse(value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                {
                    timestamp = parsed;
                    hasTimestamp = true;
                }
                else if (key == "v1" && value.Length == 64)
                {
                    try { signatures.Add(Convert.FromHexString(value)); }
                    catch (FormatException) { }
                }
            }
            if (!hasTimestamp || signatures.Count == 0) return false;
            DateTimeOffset signedAt;
            try { signedAt = DateTimeOffset.FromUnixTimeSeconds(timestamp); }
            catch (ArgumentOutOfRangeException) { return false; }
            if ((now - signedAt).Duration() > Tolerance) return false;

            var prefix = Encoding.UTF8.GetBytes(timestamp.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".");
            var signed = new byte[prefix.Length + payload.Length];
            Buffer.BlockCopy(prefix, 0, signed, 0, prefix.Length);
            Buffer.BlockCopy(payload, 0, signed, prefix.Length, payload.Length);
            var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed);
            var valid = false;
            foreach (var signature in signatures)
            {
                valid |= CryptographicOperations.FixedTimeEquals(expected, signature);
            }
            return valid;
        }
    }
}
