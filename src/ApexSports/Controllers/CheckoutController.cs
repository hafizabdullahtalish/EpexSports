using System.Security.Claims;
using ApexSports.Data;
using ApexSports.Models;
using ApexSports.Services;
using ApexSports.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApexSports.Controllers;

[Authorize]
public class CheckoutController(AppDbContext db) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task<CheckoutVm> BuildVm()
    {
        var items = await db.CartItems.Include(c => c.Product).Include(c => c.Variant)
            .Where(c => c.UserId == UserId).ToListAsync();
        var subtotal = StoreLogic.CartSubtotal(items.Select(i =>
            (StoreLogic.EffectivePrice(i.Product!.Price, i.Variant!.PriceAdjustment), i.Quantity)));
        return new CheckoutVm
        {
            Items = items, Subtotal = subtotal, DeliveryFee = StoreLogic.DeliveryFee(subtotal),
            Addresses = await db.Addresses.Where(a => a.UserId == UserId).OrderByDescending(a => a.IsDefault).ToListAsync()
        };
    }

    public async Task<IActionResult> Index()
    {
        var vm = await BuildVm();
        if (!vm.Items.Any()) { TempData["Error"] = "Your cart is empty."; return RedirectToAction("Index", "Cart"); }
        vm.AddressId = vm.Addresses.FirstOrDefault(a => a.IsDefault)?.Id ?? vm.Addresses.FirstOrDefault()?.Id;
        vm.UseNewAddress = !vm.Addresses.Any();
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutVm form)
    {
        var vm = await BuildVm();
        if (!vm.Items.Any()) return RedirectToAction("Index", "Cart");

        Address ship;
        if (form.UseNewAddress || form.AddressId is null)
        {
            if (string.IsNullOrWhiteSpace(form.NewAddress.FullName) || string.IsNullOrWhiteSpace(form.NewAddress.Phone)
                || string.IsNullOrWhiteSpace(form.NewAddress.Line1) || string.IsNullOrWhiteSpace(form.NewAddress.City))
            {
                TempData["Error"] = "Please complete the delivery address.";
                vm.UseNewAddress = true; vm.NewAddress = form.NewAddress;
                return View("Index", vm);
            }
            ship = new Address
            {
                UserId = UserId, FullName = form.NewAddress.FullName.Trim(), Phone = form.NewAddress.Phone.Trim(),
                Line1 = form.NewAddress.Line1.Trim(), City = form.NewAddress.City.Trim(),
                PostalCode = form.NewAddress.PostalCode.Trim(), IsDefault = !vm.Addresses.Any()
            };
            db.Addresses.Add(ship);
        }
        else
        {
            var found = vm.Addresses.FirstOrDefault(a => a.Id == form.AddressId.Value);
            if (found is null) { TempData["Error"] = "Choose one of your saved addresses."; return View("Index", vm); }
            ship = found;
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var item in vm.Items)
        {
            var variant = await db.ProductVariants.FirstAsync(v => v.Id == item.VariantId);
            if (!StoreLogic.IsValidQuantity(item.Quantity, variant.Stock))
            {
                await tx.RollbackAsync();
                TempData["Error"] = $"'{item.Product!.Name}' ({variant.Label}) no longer has enough stock.";
                return RedirectToAction("Index", "Cart");
            }
            variant.Stock -= item.Quantity;
        }
        var order = new Order
        {
            OrderNumber = StoreLogic.NewOrderNumber(DateTime.UtcNow, Random.Shared.Next()),
            UserId = UserId, Status = OrderStatus.Pending, Subtotal = vm.Subtotal,
            DeliveryFee = vm.DeliveryFee, Total = vm.Total,
            PaymentMethod = "Cash on Delivery", PaymentStatus = "Pending",
            ShipFullName = ship.FullName, ShipPhone = ship.Phone, ShipLine1 = ship.Line1,
            ShipCity = ship.City, ShipPostalCode = ship.PostalCode,
            Items = vm.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId, VariantId = i.VariantId, ProductName = i.Product!.Name,
                VariantLabel = i.Variant!.Label,
                UnitPrice = StoreLogic.EffectivePrice(i.Product.Price, i.Variant.PriceAdjustment),
                Quantity = i.Quantity
            }).ToList()
        };
        db.Orders.Add(order);
        db.CartItems.RemoveRange(vm.Items);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        TempData["Success"] = $"Order {order.OrderNumber} placed! Pay cash on delivery.";
        return RedirectToAction("OrderDetails", "Account", new { id = order.Id });
    }
}
