using System.Security.Claims;
using ApexSports.Data;
using ApexSports.Models;
using ApexSports.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApexSports.Controllers;

[Authorize]
public class CartController(AppDbContext db) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var items = await db.CartItems.Include(c => c.Product).Include(c => c.Variant)
            .Where(c => c.UserId == UserId).ToListAsync();
        ViewBag.Subtotal = StoreLogic.CartSubtotal(items.Select(i =>
            (StoreLogic.EffectivePrice(i.Product!.Price, i.Variant!.PriceAdjustment), i.Quantity)));
        ViewBag.DeliveryFee = StoreLogic.DeliveryFee((decimal)ViewBag.Subtotal);
        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int variantId, int quantity = 1)
    {
        var variant = await db.ProductVariants.Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == variantId && v.ProductId == productId && v.Product!.IsActive);
        if (variant is null) { TempData["Error"] = "Please choose a valid size/option."; return RedirectToAction("Index", "Shop"); }
        var existing = await db.CartItems.FirstOrDefaultAsync(c => c.UserId == UserId && c.VariantId == variantId);
        var wanted = (existing?.Quantity ?? 0) + quantity;
        if (!StoreLogic.IsValidQuantity(wanted, variant.Stock))
        {
            TempData["Error"] = variant.Stock <= 0 ? "That option is out of stock." : $"Only {variant.Stock} available for that option.";
            return RedirectToAction("Details", "Shop", new { id = productId });
        }
        if (existing is null) db.CartItems.Add(new CartItem { UserId = UserId, ProductId = productId, VariantId = variantId, Quantity = quantity });
        else existing.Quantity = wanted;
        await db.SaveChangesAsync();
        TempData["Success"] = "Added to cart.";
        return RedirectToAction(nameof(Index));
    }

    // quantity = value in the number box; step = -1 / +1 from the minus / plus buttons (0 when typing + Update).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, int quantity, int step = 0)
    {
        var item = await db.CartItems.Include(c => c.Variant).FirstOrDefaultAsync(c => c.Id == id && c.UserId == UserId);
        if (item is null) return NotFound();
        var target = step != 0 ? item.Quantity + Math.Clamp(step, -1, 1) : quantity;
        if (target <= 0) db.CartItems.Remove(item);
        else if (!StoreLogic.IsValidQuantity(target, item.Variant!.Stock))
            TempData["Error"] = $"Only {item.Variant.Stock} available.";
        else item.Quantity = target;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        var item = await db.CartItems.FirstOrDefaultAsync(c => c.Id == id && c.UserId == UserId);
        if (item is not null) { db.CartItems.Remove(item); await db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }
}