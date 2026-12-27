using FashionStore.Business;
using FashionStore.Core;
using FashionStore.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FashionStore.Web.Controllers;

[Authorize(Policy = "ShoppingClient")]
public class OrdersController(ApplicationDbContext db, UserManager<ApplicationUser> users, CommerceService commerce) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Orders.AsNoTracking().Where(o => o.UserId == users.GetUserId(User))
        .Include(o => o.Payments).OrderByDescending(o => o.Id).ToListAsync());
    public async Task<IActionResult> Details(int id)
    {
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Payments)
            .SingleOrDefaultAsync(o => o.Id == id && o.UserId == users.GetUserId(User));
        return order is null ? NotFound() : View(order);
    }
    [HttpPost] public async Task<IActionResult> Cancel(int id)
    {
        try { await commerce.ChangeStatus(id, OrderStatus.Cancelled, users.GetUserId(User)); }
        catch (InvalidOperationException e) { TempData["Message"] = e.Message; }
        return RedirectToAction(nameof(Details), new { id });
    }
}
