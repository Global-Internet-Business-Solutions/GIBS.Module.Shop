using System;
using System.Globalization;

namespace GIBS.Module.Shop.Models
{
    public static class SalesTax
    {
        public const string DefaultLabel = "Sales tax";
        public const int MaxLabelLength = 50;
        public const decimal MaxPercentage = 100m;

        // Percentage is entered as a percent (6.25 means 6.25%) with at most four decimal places.
        public static bool TryParsePercentage(string text, out decimal percentage)
        {
            percentage = 0m;
            if (string.IsNullOrWhiteSpace(text)) return true;
            return decimal.TryParse(text.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out percentage) &&
                IsValidPercentage(percentage);
        }

        public static bool IsValidPercentage(decimal percentage) =>
            percentage >= 0m && percentage <= MaxPercentage && decimal.Round(percentage, 4) == percentage;

        public static string NormalizeLabel(string label)
        {
            var value = label?.Trim();
            if (string.IsNullOrEmpty(value)) return DefaultLabel;
            return value.Length <= MaxLabelLength ? value : value[..MaxLabelLength];
        }

        // Tax applies to the item subtotal only; shipping is not taxed.
        public static decimal Calculate(decimal subtotal, decimal percentage) =>
            decimal.Round(subtotal * percentage / 100m, 2, MidpointRounding.AwayFromZero);
    }
}
