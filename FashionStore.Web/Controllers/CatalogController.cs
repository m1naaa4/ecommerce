using FashionStore.Data;
using FashionStore.Business;
using FashionStore.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FashionStore.Web.Controllers;

public class CatalogController(ApplicationDbContext db, CommerceService commerce) : Controller
{
    public async Task<IActionResult> Index(string? search, int? category, string? size, string? color, string? sort, int page = 1, bool sale = false)
    {
        var q = db.Products.AsNoTracking().Where(p => p.Active && p.Category.Active);
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(p => p.Name.Contains(search));
        if (category.HasValue) q = q.Where(p => p.CategoryId == category);
        if (!string.IsNullOrEmpty(size)) q = q.Where(p => p.Variants.Any(v => v.Size == size && v.Stock > 0));
        if (!string.IsNullOrEmpty(color)) q = q.Where(p => p.Variants.Any(v => v.Color == color && v.Stock > 0 && (size == null || v.Size == size)));
        if (sale) q = q.Where(p => db.Promotions.Any(d => d.Active &&
            (d.Kind == Core.PromotionKind.Percentage || (d.Kind == Core.PromotionKind.Category && d.CategoryId == p.CategoryId))
            && d.Starts <= DateTime.UtcNow && d.Ends > DateTime.UtcNow));
        var now = DateTime.UtcNow;
        var automatic = db.Promotions.Where(d => d.Active && d.Starts <= now && d.Ends > now);
        var priced = q.Select(p => new { Product = p, Percent = automatic.Where(d =>
            d.Kind == Core.PromotionKind.Percentage || (d.Kind == Core.PromotionKind.Category && d.CategoryId == p.CategoryId))
            .Select(d => (decimal?)d.Amount).Max() ?? 0 });
        q = sort switch {
            "low" => priced.OrderBy(x => x.Product.Price * (1 - x.Percent / 100)).ThenBy(x => x.Product.Id).Select(x => x.Product),
            "high" => priced.OrderByDescending(x => x.Product.Price * (1 - x.Percent / 100)).ThenBy(x => x.Product.Id).Select(x => x.Product),
            _ => q.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };
        const int count = 12;
        int pages = Math.Max(1, (int)Math.Ceiling(await q.CountAsync() / (double)count));
        page = Math.Clamp(page, 1, pages);
        var model = new CatalogModel {
            Products = await q.Include(p => p.Images).Include(p => p.Variants).Skip((page - 1) * count).Take(count).ToListAsync(),
            Categories = await db.Categories.Where(c => c.Active).ToListAsync(),
            Sizes = await db.ProductVariants.Where(v => v.Product.Active).Select(v => v.Size).Distinct().OrderBy(x => x).ToListAsync(),
            Colors = await db.ProductVariants.Where(v => v.Product.Active).Select(v => v.Color).Distinct().OrderBy(x => x).ToListAsync(),
            Search = search, Category = category, Size = size, Color = color, Sort = sort, Sale = sale, Page = page, Pages = pages
        };
        await commerce.ApplyDisplayPrices(model.Products);
        return View(model);
    }
    public async Task<IActionResult> Details(int id)
    {
        var p = await db.Products.AsNoTracking().Include(p => p.Images).Include(p => p.Variants)
            .Include(p => p.Category).SingleOrDefaultAsync(p => p.Id == id && p.Active && p.Category.Active);
        if (p is null) return NotFound();
        var related = await db.Products.AsNoTracking().Where(x => x.Active && x.CategoryId == p.CategoryId && x.Id != id)
            .Include(x => x.Images).Include(x => x.Variants).OrderBy(x => x.Id).Take(4).ToListAsync();
        await commerce.ApplyDisplayPrices(related.Prepend(p));
        ViewBag.Related = related;
        return View(p);
    }
}
