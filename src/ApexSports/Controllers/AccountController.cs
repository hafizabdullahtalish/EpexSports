using System.Security.Claims;
using ApexSports.Data;
using ApexSports.Models;
using ApexSports.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApexSports.Controllers;

public class AccountController(AppDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet] public IActionResult Register() => View(new RegisterVm());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var user = new ApplicationUser { UserName = vm.Email, Email = vm.Email, FullName = vm.FullName.Trim(), EmailConfirmed = true };
        var result = await users.CreateAsync(user, vm.Password);
        if (!result.Succeeded) { foreach (var e in result.Errors) ModelState.AddModelError("", e.Description); return View(vm); }
        await users.AddToRoleAsync(user, "Customer");
        await signIn.SignInAsync(user, false);
        TempData["Success"] = "Welcome to Apex Sports!";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet] public IActionResult Login(string? returnUrl = null) => View(new LoginVm { ReturnUrl = returnUrl });
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var result = await signIn.PasswordSignInAsync(vm.Email, vm.Password, vm.RememberMe, lockoutOnFailure: true);
        if (result.IsLockedOut) { ModelState.AddModelError("", "Account locked after too many attempts. Try again in 10 minutes."); return View(vm); }
        if (!result.Succeeded) { ModelState.AddModelError("", "Invalid email or password."); return View(vm); }
        if (!string.IsNullOrWhiteSpace(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl)) return Redirect(vm.ReturnUrl);
        return RedirectToAction("Index", "Home");
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); return RedirectToAction("Index", "Home"); }

    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var u = await users.GetUserAsync(User);
        return View(new ProfileVm { FullName = u!.FullName, PhoneNumber = u.PhoneNumber, Email = u.Email! });
    }
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileVm vm)
    {
        var u = await users.GetUserAsync(User);
        if (!ModelState.IsValid) { vm.Email = u!.Email!; return View(vm); }
        u!.FullName = vm.FullName.Trim(); u.PhoneNumber = vm.PhoneNumber;
        await users.UpdateAsync(u);
        TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize, HttpGet] public IActionResult ChangePassword() => View(new ChangePasswordVm());
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var u = await users.GetUserAsync(User);
        var result = await users.ChangePasswordAsync(u!, vm.CurrentPassword, vm.NewPassword);
        if (!result.Succeeded) { foreach (var e in result.Errors) ModelState.AddModelError("", e.Description); return View(vm); }
        await signIn.RefreshSignInAsync(u!);
        TempData["Success"] = "Password changed.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    public async Task<IActionResult> Addresses() =>
        View(await db.Addresses.Where(a => a.UserId == UserId).OrderByDescending(a => a.IsDefault).ToListAsync());

    [Authorize, HttpGet] public IActionResult AddAddress() => View("AddressForm", new AddressVm());
    [Authorize, HttpGet]
    public async Task<IActionResult> EditAddress(int id)
    {
        var a = await db.Addresses.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (a is null) return NotFound();
        return View("AddressForm", new AddressVm { Id = a.Id, FullName = a.FullName, Phone = a.Phone, Line1 = a.Line1, City = a.City, PostalCode = a.PostalCode, IsDefault = a.IsDefault });
    }
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAddress(AddressVm vm)
    {
        if (!ModelState.IsValid) return View("AddressForm", vm);
        Address a;
        if (vm.Id == 0) { a = new Address { UserId = UserId }; db.Addresses.Add(a); }
        else
        {
            var found = await db.Addresses.FirstOrDefaultAsync(x => x.Id == vm.Id && x.UserId == UserId);
            if (found is null) return NotFound();
            a = found;
        }
        a.FullName = vm.FullName.Trim(); a.Phone = vm.Phone.Trim(); a.Line1 = vm.Line1.Trim();
        a.City = vm.City.Trim(); a.PostalCode = vm.PostalCode.Trim();
        if (vm.IsDefault)
        {
            foreach (var other in await db.Addresses.Where(x => x.UserId == UserId && x.Id != a.Id).ToListAsync())
                other.IsDefault = false;
        }
        a.IsDefault = vm.IsDefault || !await db.Addresses.AnyAsync(x => x.UserId == UserId && x.Id != a.Id);
        await db.SaveChangesAsync();
        TempData["Success"] = "Address saved.";
        return RedirectToAction(nameof(Addresses));
    }
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var a = await db.Addresses.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (a is not null) { db.Addresses.Remove(a); await db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Addresses));
    }

    [Authorize]
    public async Task<IActionResult> Orders() =>
        View(await db.Orders.Include(o => o.Items).Where(o => o.UserId == UserId).OrderByDescending(o => o.CreatedAt).ToListAsync());

    [Authorize]
    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        return order is null ? NotFound() : View(order);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(int id)
    {
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        if (order is null) return NotFound();
        if (order.Status is OrderStatus.Pending or OrderStatus.Confirmed)
        {
            await OrderStock.RestoreAsync(db, order);
            order.Status = OrderStatus.Cancelled;
            await db.SaveChangesAsync();
            TempData["Success"] = "Order cancelled and stock restored.";
        }
        else TempData["Error"] = "This order can no longer be cancelled.";
        return RedirectToAction(nameof(OrderDetails), new { id });
    }
}

public static class OrderStock
{
    public static async Task RestoreAsync(AppDbContext db, Order order)
    {
        foreach (var item in order.Items.Where(i => i.VariantId.HasValue))
        {
            var v = await db.ProductVariants.FirstOrDefaultAsync(x => x.Id == item.VariantId!.Value);
            if (v is not null) v.Stock += item.Quantity;
        }
    }
    public static async Task<bool> TryDeductAsync(AppDbContext db, Order order)
    {
        foreach (var item in order.Items.Where(i => i.VariantId.HasValue))
        {
            var v = await db.ProductVariants.FirstOrDefaultAsync(x => x.Id == item.VariantId!.Value);
            if (v is null || v.Stock < item.Quantity) return false;
        }
        foreach (var item in order.Items.Where(i => i.VariantId.HasValue))
        {
            var v = await db.ProductVariants.FirstAsync(x => x.Id == item.VariantId!.Value);
            v.Stock -= item.Quantity;
        }
        return true;
    }
}
