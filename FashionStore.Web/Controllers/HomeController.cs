using FashionStore.Data;
using FashionStore.Business;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FashionStore.Web.ViewModels;

namespace FashionStore.Web.Controllers;

public class HomeController(ApplicationDbContext db, CommerceService commerce) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.WelcomePromo = await db.Promotions.AsNoTracking().FirstOrDefaultAsync(p => p.Code == "STYLE15" &&
            p.Active && p.Starts <= DateTime.UtcNow && p.Ends > DateTime.UtcNow);
        var q = db.Products.AsNoTracking().Where(p => p.Active && p.Category.Active).Include(p => p.Images).Include(p => p.Variants);
        var model = new HomeModel {
            New = await q.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).Take(4).ToListAsync(),
            Best = await q.Where(p => p.BestSeller).OrderBy(p => p.Id).Take(4).ToListAsync(),
            Categories = await db.Categories.Where(c => c.Active).ToListAsync()
        };
        await commerce.ApplyDisplayPrices(model.New.Concat(model.Best));
        return View(model);
    }
    [HttpPost]
    public async Task<IActionResult> Subscribe(string email)
    {
        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email) || string.IsNullOrWhiteSpace(email) || email.Length > 254)
            TempData["Message"] = "Enter a valid email address.";
        else
        {
            email = email.Trim().ToLowerInvariant();
            if (!await db.NewsletterSubscribers.AnyAsync(s => s.Email == email))
            {
                db.NewsletterSubscribers.Add(new() { Email = email });
                try { await db.SaveChangesAsync(); } catch (DbUpdateException) { }
            }
            TempData["Message"] = "Thank you for subscribing.";
        }
        return RedirectToAction(nameof(Index), null, "newsletter");
    }
    public IActionResult Error() => View();
}
