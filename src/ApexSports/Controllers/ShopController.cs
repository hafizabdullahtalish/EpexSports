using System.Security.Claims;
using ApexSports.Data;
using ApexSports.Models;
using ApexSports.Services;
using ApexSports.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApexSports.Controllers;

public class ShopController(AppDbContext db) : Controller
{
    private const int PageSize = 9;

    public async Task<IActionResult> Index(string? search, int? categoryId, string? sport, SkillLevel? skill, string sort = "featured", int page = 1)
    {
        var q = db.Products.Include(p => p.Category).Include(p => p.Variants).Include(p => p.Reviews)
            .Where(p => p.IsActive).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(p => p.Name.Contains(search) || p.Brand.Contains(search) || p.Sport.Contains(search));
        if (categoryId.HasValue) q = q.Where(p => p.CategoryId == categoryId.Value);
        if (!string.IsNullOrWhiteSpace(sport)) q = q.Where(p => p.Sport == sport);
        if (skill.HasValue) q = q.Where(p => p.SkillLevel == skill.Value);
        q = sort switch
        {
            "price-asc" => q.OrderBy(p => p.Price),
            "price-desc" => q.OrderByDescending(p => p.Price),
            "name" => q.OrderBy(p => p.Name),
            "newest" => q.OrderByDescending(p => p.Id),
            _ => q.OrderByDescending(p => p.IsFeatured).ThenBy(p => p.Name)
        };
        var total = await q.CountAsync();
        page = Math.Max(1, page);
        var vm = new ShopVm
        {
            Products = await q.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Categories = await db.Categories.OrderBy(c => c.Name).ToListAsync(),
            Sports = await db.Products.Where(p => p.IsActive).Select(p => p.Sport).Distinct().OrderBy(s => s).ToListAsync(),
            Search = search,
            CategoryId = categoryId,
            Sport = sport,
            Skill = skill,
            Sort = sort,
            Page = page,
            TotalCount = total,
            TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize))
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await db.Products.Include(p => p.Category).Include(p => p.Variants)
            .Include(p => p.Reviews.Where(r => r.IsApproved)).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
        if (product is null) return NotFound();
        ViewBag.Related = await db.Products.Include(p => p.Category).Include(p => p.Variants).Include(p => p.Reviews)
            .Where(p => p.IsActive && p.Id != id && p.CategoryId == product.CategoryId).Take(4).ToListAsync();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        ViewBag.CanReview = false;
        ViewBag.ReviewState = userId is null ? "guest" : "noorder";
        if (userId is not null)
        {
            var delivered = await db.Orders.AnyAsync(o => o.UserId == userId && o.Status == OrderStatus.Delivered
                && o.Items.Any(i => i.ProductId == id));
            var reviewed = await db.Reviews.AnyAsync(r => r.ProductId == id && r.UserId == userId);
            ViewBag.CanReview = StoreLogic.CanReview(delivered, reviewed);
            ViewBag.ReviewState = reviewed ? "reviewed" : (delivered ? "can" : "noorder");
        }
        return View(product);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int productId, int rating, string title, string comment)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var delivered = await db.Orders.AnyAsync(o => o.UserId == userId && o.Status == OrderStatus.Delivered
            && o.Items.Any(i => i.ProductId == productId));
        var reviewed = await db.Reviews.AnyAsync(r => r.ProductId == productId && r.UserId == userId);
        if (!StoreLogic.CanReview(delivered, reviewed))
        {
            TempData["Error"] = "Only customers with a delivered order for this product can review it (once).";
            return RedirectToAction(nameof(Details), new { id = productId });
        }
        db.Reviews.Add(new Review
        {
            ProductId = productId,
            UserId = userId,
            Rating = Math.Clamp(rating, 1, 5),
            Title = (title ?? "").Trim()[..Math.Min(120, (title ?? "").Trim().Length)],
            Comment = (comment ?? "").Trim()[..Math.Min(1000, (comment ?? "").Trim().Length)],
            IsApproved = true
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "Thanks! Your review is live.";
        return RedirectToAction(nameof(Details), new { id = productId });
    }
}