using ApexSports.Controllers;
using ApexSports.Data;
using ApexSports.Models;
using ApexSports.Services;
using ApexSports.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApexSports.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class DashboardController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Customers = await db.Users.CountAsync();
        ViewBag.Products = await db.Products.CountAsync();
        ViewBag.Orders = await db.Orders.CountAsync();
        ViewBag.Sales = await db.Orders.Where(o => o.Status != OrderStatus.Cancelled).SumAsync(o => (decimal?)o.Total) ?? 0;
        ViewBag.Pending = await db.Orders.CountAsync(o => o.Status == OrderStatus.Pending);
        ViewBag.LowStock = await db.ProductVariants.Include(v => v.Product).Where(v => v.Stock <= 5)
            .OrderBy(v => v.Stock).Take(10).ToListAsync();
        ViewBag.RecentOrders = await db.Orders.Include(o => o.User).OrderByDescending(o => o.CreatedAt).Take(8).ToListAsync();
        ViewBag.ByStatus = await db.Orders.GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
        return View();
    }
}

[Area("Admin"), Authorize(Roles = "Admin")]
public class ProductsController(AppDbContext db, IWebHostEnvironment env, ILogger<ProductsController> log) : Controller
{
    public async Task<IActionResult> Index(string? search)
    {
        var q = db.Products.Include(p => p.Category).Include(p => p.Variants).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(p => p.Name.Contains(search) || p.Brand.Contains(search));
        return View(await q.OrderBy(p => p.Name).ToListAsync());
    }
    [HttpGet]
    public async Task<IActionResult> Create() => View("Form", new ProductFormVm
    {
        Categories = await db.Categories.OrderBy(c => c.Name).ToListAsync(),
        VariantsText = "Standard||20|0"
    });
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await db.Products.Include(x => x.Variants).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        return View("Form", new ProductFormVm
        {
            Id = p.Id,
            Name = p.Name,
            Brand = p.Brand,
            Sport = p.Sport,
            SkillLevel = p.SkillLevel,
            Description = p.Description,
            Price = p.Price,
            CompareAtPrice = p.CompareAtPrice,
            ImagePath = p.ImagePath,
            IsActive = p.IsActive,
            IsFeatured = p.IsFeatured,
            CategoryId = p.CategoryId,
            VariantsText = StoreLogic.VariantsToText(p.Variants),
            Categories = await db.Categories.OrderBy(c => c.Name).ToListAsync()
        });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ProductFormVm vm)
    {
        vm.Categories = await db.Categories.OrderBy(c => c.Name).ToListAsync();
        if (!ModelState.IsValid) return View("Form", vm);
        Product p;
        if (vm.Id == 0) { p = new Product(); db.Products.Add(p); }
        else
        {
            var found = await db.Products.Include(x => x.Variants).FirstOrDefaultAsync(x => x.Id == vm.Id);
            if (found is null) return NotFound();
            p = found;
        }
        p.Name = vm.Name.Trim(); p.Brand = vm.Brand.Trim(); p.Sport = vm.Sport.Trim();
        p.SkillLevel = vm.SkillLevel; p.Description = vm.Description.Trim();
        p.Price = vm.Price; p.CompareAtPrice = vm.CompareAtPrice;
        p.IsActive = vm.IsActive; p.IsFeatured = vm.IsFeatured; p.CategoryId = vm.CategoryId;
        if (!string.IsNullOrWhiteSpace(vm.ImagePath)) p.ImagePath = vm.ImagePath.Trim();

        if (vm.ImageUpload is { Length: > 0 })
        {
            var ext = Path.GetExtension(vm.ImageUpload.FileName).ToLowerInvariant();
            if (!new[] { ".jpg", ".jpeg", ".png", ".webp", ".svg" }.Contains(ext) || vm.ImageUpload.Length > 5 * 1024 * 1024)
            {
                ModelState.AddModelError("", "Image must be jpg/png/webp/svg and under 5 MB.");
                return View("Form", vm);
            }
            try
            {
                var root = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
                var dir = Path.Combine(root, "uploads");
                Directory.CreateDirectory(dir);
                var fileName = $"{Guid.NewGuid():N}{ext}";
                await using (var stream = System.IO.File.Create(Path.Combine(dir, fileName)))
                    await vm.ImageUpload.CopyToAsync(stream);
                p.ImagePath = $"/uploads/{fileName}";
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Product image upload failed.");
                ModelState.AddModelError("", "Image could not be saved: " + ex.Message);
                return View("Form", vm);
            }
        }
        if (string.IsNullOrWhiteSpace(p.ImagePath)) p.ImagePath = "/images/products/placeholder.svg";

        var parsed = StoreLogic.ParseVariants(vm.VariantsText ?? "");
        if (!parsed.Any()) parsed.Add(new ProductVariant { SizeLabel = "Standard", Stock = 0 });
        // Replace variants that are not referenced by cart/order history; keep referenced ones updated in place.
        var referenced = await db.CartItems.Select(c => c.VariantId)
            .Concat(db.OrderItems.Where(i => i.VariantId.HasValue).Select(i => i.VariantId!.Value)).Distinct().ToListAsync();
        foreach (var old in p.Variants.ToList())
        {
            var match = parsed.FirstOrDefault(v => v.SizeLabel == old.SizeLabel && v.Colour == old.Colour);
            if (match is not null) { old.Stock = match.Stock; old.PriceAdjustment = match.PriceAdjustment; parsed.Remove(match); }
            else if (!referenced.Contains(old.Id)) db.ProductVariants.Remove(old);
            else old.Stock = 0;
        }
        foreach (var v in parsed) { v.Product = p; db.ProductVariants.Add(v); }
        await db.SaveChangesAsync();
        TempData["Success"] = "Product saved.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (p is not null)
        {
            if (await db.OrderItems.AnyAsync(i => i.ProductId == id))
            { p.IsActive = false; TempData["Success"] = "Product has order history, so it was deactivated instead of deleted."; }
            else { db.Products.Remove(p); TempData["Success"] = "Product deleted."; }
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}

[Area("Admin"), Authorize(Roles = "Admin")]
public class CategoriesController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Categories.Include(c => c.Products).OrderBy(c => c.Name).ToListAsync());
    [HttpGet] public IActionResult Create() => View("Form", new CategoryFormVm());
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await db.Categories.FindAsync(id);
        return c is null ? NotFound() : View("Form", new CategoryFormVm { Id = c.Id, Name = c.Name, Description = c.Description, ImagePath = c.ImagePath });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(CategoryFormVm vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        Category c;
        if (vm.Id == 0) { c = new Category(); db.Categories.Add(c); }
        else { var f = await db.Categories.FindAsync(vm.Id); if (f is null) return NotFound(); c = f; }
        c.Name = vm.Name.Trim(); c.Description = vm.Description.Trim(); c.ImagePath = vm.ImagePath.Trim();
        await db.SaveChangesAsync();
        TempData["Success"] = "Category saved.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await db.Categories.Include(x => x.Products).FirstOrDefaultAsync(x => x.Id == id);
        if (c is not null)
        {
            if (c.Products.Any()) TempData["Error"] = "Cannot delete a category that still has products.";
            else { db.Categories.Remove(c); await db.SaveChangesAsync(); TempData["Success"] = "Category deleted."; }
        }
        return RedirectToAction(nameof(Index));
    }
}

[Area("Admin"), Authorize(Roles = "Admin")]
public class OrdersController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(OrderStatus? status)
    {
        var q = db.Orders.Include(o => o.User).Include(o => o.Items).AsQueryable();
        if (status.HasValue) q = q.Where(o => o.Status == status.Value);
        ViewBag.Status = status;
        return View(await q.OrderByDescending(o => o.CreatedAt).ToListAsync());
    }
    public async Task<IActionResult> Details(int id)
    {
        var o = await db.Orders.Include(x => x.User).Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        return o is null ? NotFound() : View(o);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status, string? paymentStatus)
    {
        var o = await db.Orders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (o is null) return NotFound();
        if (status == OrderStatus.Cancelled && o.Status != OrderStatus.Cancelled)
            await OrderStock.RestoreAsync(db, o);
        else if (o.Status == OrderStatus.Cancelled && status != OrderStatus.Cancelled)
        {
            if (!await OrderStock.TryDeductAsync(db, o))
            {
                TempData["Error"] = "Not enough stock to un-cancel this order.";
                return RedirectToAction(nameof(Details), new { id });
            }
        }
        o.Status = status;
        if (!string.IsNullOrWhiteSpace(paymentStatus)) o.PaymentStatus = paymentStatus;
        if (status == OrderStatus.Delivered && o.PaymentStatus == "Pending") o.PaymentStatus = "Paid";
        await db.SaveChangesAsync();
        TempData["Success"] = "Order updated.";
        return RedirectToAction(nameof(Details), new { id });
    }
}

[Area("Admin"), Authorize(Roles = "Admin")]
public class CustomersController(AppDbContext db, UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await db.Users.OrderBy(u => u.FullName).ToListAsync();
        ViewBag.OrderCounts = await db.Orders.GroupBy(o => o.UserId)
            .Select(g => new { g.Key, Count = g.Count(), Spent = g.Where(o => o.Status != OrderStatus.Cancelled).Sum(o => o.Total) })
            .ToDictionaryAsync(x => x.Key, x => (x.Count, x.Spent));
        return View(list);
    }
    public async Task<IActionResult> History(string id)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();
        ViewBag.Customer = user;
        return View(await db.Orders.Include(o => o.Items).Where(o => o.UserId == id)
            .OrderByDescending(o => o.CreatedAt).ToListAsync());
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(string id)
    {
        var user = await users.FindByIdAsync(id);
        if (user is not null && !await users.IsInRoleAsync(user, "Admin"))
        {
            if (await users.IsLockedOutAsync(user)) await users.SetLockoutEndDateAsync(user, null);
            else await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            TempData["Success"] = "Customer lock state updated.";
        }
        return RedirectToAction(nameof(Index));
    }
}

[Area("Admin"), Authorize(Roles = "Admin")]
public class ReviewsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Reviews.Include(r => r.Product).Include(r => r.User)
            .OrderByDescending(r => r.CreatedAt).ToListAsync());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var r = await db.Reviews.FindAsync(id);
        if (r is not null) { r.IsApproved = !r.IsApproved; await db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await db.Reviews.FindAsync(id);
        if (r is not null) { db.Reviews.Remove(r); await db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }
}

[Area("Admin"), Authorize(Roles = "Admin")]
public class ReportsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var valid = db.Orders.Where(o => o.Status != OrderStatus.Cancelled);
        ViewBag.TotalSales = await valid.SumAsync(o => (decimal?)o.Total) ?? 0;
        ViewBag.OrderCount = await valid.CountAsync();
        ViewBag.AverageOrder = ViewBag.OrderCount > 0 ? (decimal)ViewBag.TotalSales / (int)ViewBag.OrderCount : 0;
        ViewBag.ByStatus = await db.Orders.GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count(), Amount = g.Sum(o => o.Total) }).ToListAsync();
        ViewBag.ByProduct = await db.OrderItems.Where(i => i.Order!.Status != OrderStatus.Cancelled)
            .GroupBy(i => i.ProductName)
            .Select(g => new { Name = g.Key, Qty = g.Sum(i => i.Quantity), Amount = g.Sum(i => i.UnitPrice * i.Quantity) })
            .OrderByDescending(x => x.Amount).Take(15).ToListAsync();
        ViewBag.ByCategory = await db.OrderItems.Where(i => i.Order!.Status != OrderStatus.Cancelled && i.ProductId.HasValue)
            .Join(db.Products, i => i.ProductId, p => p.Id, (i, p) => new { i, p })
            .GroupBy(x => x.p.Category!.Name)
            .Select(g => new { Name = g.Key, Qty = g.Sum(x => x.i.Quantity), Amount = g.Sum(x => x.i.UnitPrice * x.i.Quantity) })
            .OrderByDescending(x => x.Amount).ToListAsync();
        return View();
    }
}