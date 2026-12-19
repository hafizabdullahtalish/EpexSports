using ApexSports.Models;
using ApexSports.Services;
using Xunit;

namespace ApexSports.Tests;

public class StoreLogicTests
{
    [Theory]
    [InlineData(0, 0)] [InlineData(5000, 350)] [InlineData(9999, 350)] [InlineData(10000, 0)] [InlineData(25000, 0)]
    public void DeliveryFee_Rules(decimal subtotal, decimal expected) =>
        Assert.Equal(expected, StoreLogic.DeliveryFee(subtotal));

    [Fact] public void EffectivePrice_AppliesAdjustment() => Assert.Equal(22999m, StoreLogic.EffectivePrice(24999m, -2000m));
    [Fact] public void EffectivePrice_NeverNegative() => Assert.Equal(0m, StoreLogic.EffectivePrice(100m, -500m));

    [Fact]
    public void CartSubtotal_SumsLines() =>
        Assert.Equal(10500m, StoreLogic.CartSubtotal(new[] { (3500m, 2), (1750m, 2) }));

    [Theory]
    [InlineData(1, 5, true)] [InlineData(5, 5, true)] [InlineData(6, 5, false)] [InlineData(0, 5, false)] [InlineData(1, 0, false)]
    public void Quantity_MustFitStock(int qty, int stock, bool expected) =>
        Assert.Equal(expected, StoreLogic.IsValidQuantity(qty, stock));

    [Theory]
    [InlineData(0, "Out of Stock")] [InlineData(3, "Only 3 left")] [InlineData(20, "In Stock")]
    public void Availability_Labels(int stock, string expected) =>
        Assert.Equal(expected, StoreLogic.AvailabilityLabel(stock));

    [Fact] public void Discount_Percent() => Assert.Equal(22, StoreLogic.DiscountPercent(24999m, 31999m));
    [Fact] public void Discount_NoneWhenNoCompare() => Assert.Null(StoreLogic.DiscountPercent(100m, null));
    [Fact] public void Discount_NoneWhenCompareLower() => Assert.Null(StoreLogic.DiscountPercent(100m, 90m));

    [Fact]
    public void OrderNumber_Format()
    {
        var n = StoreLogic.NewOrderNumber(new DateTime(2026, 12, 17), 123456);
        Assert.Equal("AS-20261217-123456", n);
    }

    [Theory]
    [InlineData(true, false, true)] [InlineData(true, true, false)] [InlineData(false, false, false)]
    public void Review_OnlyDeliveredOnce(bool delivered, bool reviewed, bool expected) =>
        Assert.Equal(expected, StoreLogic.CanReview(delivered, reviewed));

    [Fact]
    public void ParseVariants_FullAndPartialLines()
    {
        var v = StoreLogic.ParseVariants("UK 9|Black|12|0\nUK 10|Black|7|500\nStandard\n\n8kg||-3|");
        Assert.Equal(4, v.Count);
        Assert.Equal("UK 9 / Black", v[0].Label);
        Assert.Equal(500m, v[1].PriceAdjustment);
        Assert.Equal("Standard", v[2].SizeLabel);
        Assert.Equal(0, v[3].Stock); // negative stock clamped
    }

    [Fact]
    public void Variants_RoundTrip()
    {
        var text = StoreLogic.VariantsToText(new[]
        {
            new ProductVariant { SizeLabel = "SH", Colour = "Natural", Stock = 14, PriceAdjustment = 0 }
        });
        Assert.Equal("SH|Natural|14|0", text);
    }

    [Fact]
    public void Product_TotalStockAndRating()
    {
        var p = new Product
        {
            Variants = new() { new() { Stock = 4 }, new() { Stock = 6 } },
            Reviews = new()
            {
                new() { Rating = 5, IsApproved = true },
                new() { Rating = 3, IsApproved = true },
                new() { Rating = 1, IsApproved = false }
            }
        };
        Assert.Equal(10, p.TotalStock);
        Assert.Equal(4.0, p.AverageRating);
    }

    [Fact]
    public void SkillLevels_Exist() =>
        Assert.Equal(new[] { "Beginner", "Intermediate", "Pro" }, Enum.GetNames<SkillLevel>());

    [Fact]
    public void OrderStatuses_CoverLifecycle() =>
        Assert.Contains("Delivered", Enum.GetNames<OrderStatus>());
}
