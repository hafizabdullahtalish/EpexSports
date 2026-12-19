using ApexSports.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApexSports.Controllers;

public class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Categories = await db.Categories.OrderBy(c => c.Name).ToListAsync();
        ViewBag.Featured = await db.Products.Include(p => p.Category).Include(p => p.Variants).Include(p => p.Reviews)
            .Where(p => p.IsActive && p.IsFeatured).Take(8).ToListAsync();
        ViewBag.NewArrivals = await db.Products.Include(p => p.Category).Include(p => p.Variants).Include(p => p.Reviews)
            .Where(p => p.IsActive).OrderByDescending(p => p.Id).Take(4).ToListAsync();
        return View();
    }
    public IActionResult About() => View();
    public IActionResult SizeGuide() => View();
    public IActionResult Error() => View();
}
