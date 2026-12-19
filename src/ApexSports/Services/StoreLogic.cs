using ApexSports.Models;

namespace ApexSports.Services;

/// <summary>Pure, testable business rules. Controllers always recalculate from the database.</summary>
public static class StoreLogic
{
    public const decimal StandardDeliveryFee = 350m;
    public const decimal FreeDeliveryThreshold = 10000m;

    public static decimal DeliveryFee(decimal subtotal) =>
        subtotal <= 0 ? 0m : subtotal >= FreeDeliveryThreshold ? 0m : StandardDeliveryFee;

    public static decimal EffectivePrice(decimal basePrice, decimal adjustment) =>
        Math.Max(0m, basePrice + adjustment);

    public static decimal CartSubtotal(IEnumerable<(decimal UnitPrice, int Quantity)> lines) =>
        lines.Sum(l => l.UnitPrice * l.Quantity);

    public static bool IsValidQuantity(int quantity, int stock) => quantity >= 1 && quantity <= stock;

    public static string AvailabilityLabel(int stock) =>
        stock <= 0 ? "Out of Stock" : stock <= 5 ? $"Only {stock} left" : "In Stock";

    public static int? DiscountPercent(decimal price, decimal? compareAt) =>
        compareAt is > 0 && compareAt > price
            ? (int)Math.Round((compareAt.Value - price) / compareAt.Value * 100m)
            : null;

    public static string NewOrderNumber(DateTime utcNow, int randomPart) =>
        $"AS-{utcNow:yyyyMMdd}-{Math.Abs(randomPart) % 1000000:D6}";

    public static bool CanReview(bool hasDeliveredPurchase, bool alreadyReviewed) =>
        hasDeliveredPurchase && !alreadyReviewed;

    /// <summary>Parses admin variant lines: "SizeLabel|Colour|Stock|PriceAdjustment" (last three optional).</summary>
    public static List<ProductVariant> ParseVariants(string? text)
    {
        var result = new List<ProductVariant>();
        if (string.IsNullOrWhiteSpace(text)) return result;
        foreach (var raw in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = raw.Split('|', StringSplitOptions.TrimEntries);
            if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0])) continue;
            var v = new ProductVariant { SizeLabel = parts[0] };
            if (parts.Length > 1) v.Colour = parts[1];
            if (parts.Length > 2 && int.TryParse(parts[2], out var stock)) v.Stock = Math.Max(0, stock);
            if (parts.Length > 3 && decimal.TryParse(parts[3], out var adj)) v.PriceAdjustment = adj;
            result.Add(v);
        }
        return result;
    }

    public static string VariantsToText(IEnumerable<ProductVariant> variants) =>
        string.Join("\n", variants.Select(v => $"{v.SizeLabel}|{v.Colour}|{v.Stock}|{v.PriceAdjustment}"));
}
