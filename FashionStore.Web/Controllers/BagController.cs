using FashionStore.Business;
using FashionStore.Core;
using FashionStore.Data;
using FashionStore.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FashionStore.Web.Controllers;

[Authorize(Policy = "ShoppingClient")]
public class BagController(CommerceService commerce, ApplicationDbContext db, UserManager<ApplicationUser> users) : Controller
{
    private string UserId => users.GetUserId(User)!;
    public async Task<IActionResult> Index() => View(await commerce.Cart(UserId) ?? new Cart());
    [HttpPost] public async Task<IActionResult> Add(int variantId, int quantity)
    {
        try { await commerce.Add(UserId, variantId, quantity); return RedirectToAction(nameof(Index)); }
        catch (InvalidOperationException e) { TempData["Message"] = e.Message; return RedirectToAction("Index", "Catalog"); }
    }
    [HttpPost] public async Task<IActionResult> Update(int itemId, int quantity)
    {
        try { await commerce.Update(UserId, itemId, quantity); } catch (InvalidOperationException e) { TempData["Message"] = e.Message; }
        return RedirectToAction(nameof(Index));
    }
    public async Task<IActionResult> Checkout(string? code)
    {
        var cart = await commerce.Cart(UserId);
        if (cart is null || cart.Items.Count == 0) return RedirectToAction(nameof(Index));
        return View(new CheckoutModel(cart, await commerce.Quote(cart, code), await db.Addresses.Where(a => a.UserId == UserId).ToListAsync(), code));
    }
    [HttpPost] public async Task<IActionResult> Confirm(int addressId, string? code, string outcome)
    {
        if (outcome is not ("success" or "failure")) return BadRequest();
        try
        {
            int id = await commerce.Checkout(UserId, addressId, code, outcome == "success");
            TempData["Message"] = outcome == "success" ? "Payment simulation succeeded." : "Payment simulation failed. Your bag has been retained.";
            return RedirectToAction("Details", "Orders", new { id });
        }
        catch (InvalidOperationException e) { TempData["Message"] = e.Message; return RedirectToAction(nameof(Checkout), new { code }); }
    }
}
