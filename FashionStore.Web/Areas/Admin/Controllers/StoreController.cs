using FashionStore.Business;
using FashionStore.Core;
using FashionStore.Data;
using FashionStore.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FashionStore.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
public class StoreController(ApplicationDbContext db, CommerceService commerce, IWebHostEnvironment env, UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        var paid = db.Orders.Where(o => o.Status == OrderStatus.Paid || o.Status == OrderStatus.Shipped || o.Status == OrderStatus.Delivered);
        var since = DateTime.UtcNow.Date.AddDays(-6);
        var daily = await paid.Where(o => o.CreatedAt >= since).GroupBy(o => o.CreatedAt.Date)
            .Select(g => new { Day = g.Key, Total = g.Sum(o => o.Total) }).ToListAsync();
        var best = await db.OrderItems.Where(i => paid.Select(o => o.Id).Contains(i.OrderId)).GroupBy(i => i.Name)
            .Select(g => new { Name = g.Key, Count = g.Sum(i => i.Quantity) }).OrderByDescending(x => x.Count).Take(5).ToListAsync();
        var clients = db.Users.Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id &&
            db.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == "CLIENT")));
        return View(new DashboardModel(await db.Products.CountAsync(), await clients.CountAsync(),
            await db.Orders.CountAsync(), await paid.SumAsync(o => o.Total),
            await db.Orders.CountAsync(o => o.Status == OrderStatus.PendingPayment),
            await db.Products.CountAsync(p => p.Active && !p.Variants.Any(v => v.Stock > 0)),
            await db.Orders.OrderByDescending(o => o.Id).Take(8).ToListAsync(),
            best.Select(x => new OrderItem { Name = x.Name, Quantity = x.Count }).ToList(),
            Enumerable.Range(0, 7).Select(i => daily.FirstOrDefault(d => d.Day == since.AddDays(i))?.Total ?? 0).ToList()));
    }
    public async Task<IActionResult> Products() => View(await db.Products.Include(p => p.Category).OrderBy(p => p.Name).ToListAsync());
    public async Task<IActionResult> Product(int id = 0)
    {
        ViewBag.Categories = await db.Categories.OrderBy(c => c.Name).ToListAsync();
        var p = id == 0 ? new Product { Active = true } : await db.Products.Include(p => p.Images).SingleOrDefaultAsync(p => p.Id == id);
        if (p is null) return NotFound();
        ViewBag.Images = p.Images;
        return View(new ProductEdit { Id = p.Id, Name = p.Name, Description = p.Description, Price = p.Price,
            CategoryId = p.CategoryId, Active = p.Active, BestSeller = p.BestSeller });
    }
    [HttpPost, RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 5 * 1024 * 1024)]
    public async Task<IActionResult> Product(ProductEdit m)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == m.CategoryId)) ModelState.AddModelError("CategoryId", "Choose a category.");
        string? url = null;
        if (m.Image != null && m.Image.Length > 0)
        {
            var f = m.Image;
            if (f.Length > 5 * 1024 * 1024) ModelState.AddModelError("Image", "Maximum image size is 5 MB.");
            else
            {
                using var buffer = new MemoryStream();
                await f.CopyToAsync(buffer);
                var bytes = buffer.ToArray();
                string? ext = FashionStore.Web.Services.ImageUpload.Extension(bytes);
                if (ext is null) ModelState.AddModelError("Image", "Use a JPEG, PNG or WebP image.");
                else if (ModelState.IsValid)
                {
                    var dir = Path.Combine(env.WebRootPath, "uploads"); Directory.CreateDirectory(dir);
                    var name = Guid.NewGuid().ToString("N") + ext;
                    await System.IO.File.WriteAllBytesAsync(Path.Combine(dir, name), bytes); url = "/uploads/" + name;
                }
            }
        }
        if (!ModelState.IsValid)
        {
            ViewBag.Categories = await db.Categories.ToListAsync();
            ViewBag.Images = await db.ProductImages.Where(i => i.ProductId == m.Id).ToListAsync(); return View(m);
        }
        var p = m.Id == 0 ? new Product() : await db.Products.SingleOrDefaultAsync(p => p.Id == m.Id);
        if (p is null) return NotFound();
        p.Name = m.Name; p.Description = m.Description; p.Price = m.Price; p.CategoryId = m.CategoryId;
        p.Active = m.Active; p.BestSeller = m.BestSeller;
        if (url != null) p.Images.Add(new ProductImage { Url = url });
        if (m.Id == 0) db.Products.Add(p);
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Products));
    }
    public async Task<IActionResult> Categories() => View(await db.Categories.OrderBy(c => c.Name).ToListAsync());
    public async Task<IActionResult> Category(int id = 0)
    {
        var c = id == 0 ? new Category() : await db.Categories.FindAsync(id);
        return c is null ? NotFound() : View(new CategoryEdit { Id = c.Id, Name = c.Name, Active = c.Active });
    }
    [HttpPost] public async Task<IActionResult> Category(CategoryEdit m)
    {
        if (await db.Categories.AnyAsync(c => c.Name == m.Name && c.Id != m.Id)) ModelState.AddModelError("Name", "Name already exists.");
        if (!ModelState.IsValid) return View(m);
        var c = m.Id == 0 ? new Category() : await db.Categories.FindAsync(m.Id);
        if (c is null) return NotFound();
        c.Name = m.Name; c.Active = m.Active; if (m.Id == 0) db.Categories.Add(c);
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Categories));
    }
    public async Task<IActionResult> Variants() => View(await db.ProductVariants.Include(v => v.Product).OrderBy(v => v.Product.Name).ToListAsync());
    public async Task<IActionResult> Variant(int id = 0)
    {
        ViewBag.Products = await db.Products.OrderBy(p => p.Name).ToListAsync();
        var v = id == 0 ? new ProductVariant() : await db.ProductVariants.FindAsync(id);
        return v is null ? NotFound() : View(new VariantEdit { Id = v.Id, ProductId = v.ProductId, Size = v.Size,
            Color = v.Color, Sku = v.Sku, Stock = v.Stock, Price = v.Price, Version = Convert.ToBase64String(v.Version) });
    }
    [HttpPost] public async Task<IActionResult> Variant(VariantEdit m)
    {
        if (!await db.Products.AnyAsync(p => p.Id == m.ProductId)) ModelState.AddModelError("ProductId", "Choose a product.");
        if (await db.ProductVariants.AnyAsync(v => v.Id != m.Id && (v.Sku == m.Sku || (v.ProductId == m.ProductId && v.Size == m.Size && v.Color == m.Color))))
            ModelState.AddModelError("Sku", "SKU or size/color combination already exists.");
        if (m.Id != 0)
        {
            var current = await db.ProductVariants.AsNoTracking().Where(v => v.Id == m.Id).Select(v => v.Version).SingleOrDefaultAsync();
            if (current is null) return NotFound();
            if (Convert.ToBase64String(current) != m.Version)
                ModelState.AddModelError("", "Stock changed since this form was opened. Reload the variant before editing.");
        }
        if (!ModelState.IsValid) { ViewBag.Products = await db.Products.ToListAsync(); return View(m); }
        var v = m.Id == 0 ? new ProductVariant() : await db.ProductVariants.FindAsync(m.Id);
        if (v is null) return NotFound();
        v.ProductId = m.ProductId; v.Size = m.Size; v.Color = m.Color; v.Sku = m.Sku; v.Price = m.Price;
        if (m.Id == 0)
        {
            v.Stock = m.Stock; db.ProductVariants.Add(v);
            if (m.Stock > 0) db.StockMovements.Add(new StockMovement { Variant = v, Delta = m.Stock, Reason = "Initial stock" });
        }
        else if (m.Stock != v.Stock)
        {
            db.StockMovements.Add(new StockMovement { VariantId = v.Id, Delta = m.Stock - v.Stock, Reason = "Admin adjustment" });
            v.Stock = m.Stock;
        }
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Variants));
    }
    public async Task<IActionResult> Stock() => View(await db.StockMovements.AsNoTracking().OrderByDescending(m => m.Id).Take(200).ToListAsync());
    public async Task<IActionResult> Promotions() => View(await db.Promotions.OrderByDescending(p => p.Id).ToListAsync());
    public async Task<IActionResult> Promotion(int id = 0)
    {
        ViewBag.Categories = await db.Categories.ToListAsync();
        var p = id == 0 ? new Promotion() : await db.Promotions.FindAsync(id);
        return p is null ? NotFound() : View(new PromotionEdit { Id = p.Id, Name = p.Name, Code = p.Code, Kind = p.Kind,
            Amount = p.Amount, IsFixed = p.IsFixed, CategoryId = p.CategoryId, Starts = p.Starts == default ? DateTime.UtcNow.Date : p.Starts,
            Ends = p.Ends == default ? DateTime.UtcNow.Date.AddDays(30) : p.Ends, Active = p.Active });
    }
    [HttpPost] public async Task<IActionResult> Promotion(PromotionEdit m)
    {
        if (m.Ends <= m.Starts) ModelState.AddModelError("Ends", "End must follow start.");
        if (m.Kind == PromotionKind.Code && string.IsNullOrWhiteSpace(m.Code)) ModelState.AddModelError("Code", "Code is required.");
        if (m.Kind == PromotionKind.Category && (m.CategoryId is null || !await db.Categories.AnyAsync(c => c.Id == m.CategoryId))) ModelState.AddModelError("CategoryId", "Choose a category.");
        if (!(m.Kind == PromotionKind.Code && m.IsFixed) && m.Amount > 100) ModelState.AddModelError("Amount", "Percentage cannot exceed 100.");
        if (!ModelState.IsValid) { ViewBag.Categories = await db.Categories.ToListAsync(); return View(m); }
        var p = m.Id == 0 ? new Promotion() : await db.Promotions.FindAsync(m.Id);
        if (p is null) return NotFound();
        p.Name = m.Name; p.Code = m.Code; p.Kind = m.Kind; p.Amount = m.Amount; p.IsFixed = m.IsFixed;
        p.CategoryId = m.CategoryId; p.Starts = m.Starts; p.Ends = m.Ends; p.Active = m.Active;
        if (m.Id == 0) db.Promotions.Add(p);
        await db.SaveChangesAsync(); return RedirectToAction(nameof(Promotions));
    }
    public async Task<IActionResult> Orders() => View(await db.Orders.Include(o => o.Payments).OrderByDescending(o => o.Id).ToListAsync());
    public async Task<IActionResult> Order(int id)
    {
        var o = await db.Orders.Include(o => o.Items).Include(o => o.Payments).SingleOrDefaultAsync(o => o.Id == id);
        return o is null ? NotFound() : View(o);
    }
    [HttpPost] public async Task<IActionResult> Status(int id, OrderStatus status)
    {
        try { await commerce.ChangeStatus(id, status); } catch (InvalidOperationException e) { TempData["Message"] = e.Message; }
        return RedirectToAction(nameof(Order), new { id });
    }
    public async Task<IActionResult> Customers() => View(await db.Users.Where(u => db.UserRoles.Any(ur => ur.UserId == u.Id &&
        db.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == "CLIENT"))).OrderBy(u => u.Email).ToListAsync());
    public async Task<IActionResult> Customer(string id)
    {
        var u = await db.Users.Include(u => u.Addresses).SingleOrDefaultAsync(u => u.Id == id);
        if (u is null) return NotFound();
        ViewBag.Orders = await db.Orders.Where(o => o.UserId == id).OrderByDescending(o => o.Id).ToListAsync();
        return View(u);
    }
    [HttpPost] public async Task<IActionResult> DeleteCustomer(string id)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null || !await users.IsInRoleAsync(user, "Client") || await users.IsInRoleAsync(user, "Admin")) return NotFound();
        await using var tx = await db.Database.BeginTransactionAsync();
        db.Orders.RemoveRange(await db.Orders.Where(o => o.UserId == id).ToListAsync());
        db.Carts.RemoveRange(await db.Carts.Where(c => c.UserId == id).ToListAsync());
        await db.SaveChangesAsync();
        var result = await users.DeleteAsync(user);
        if (!result.Succeeded) { TempData["Message"] = "Account deletion failed."; return RedirectToAction(nameof(Customer), new { id }); }
        await tx.CommitAsync();
        TempData["Message"] = "Customer account and associated orders deleted.";
        return RedirectToAction(nameof(Customers));
    }
    [HttpPost] public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await db.Categories.FindAsync(id);
        if (category is null) return NotFound();
        if (await db.Products.AnyAsync(p => p.CategoryId == id) || await db.Promotions.AnyAsync(p => p.CategoryId == id))
        {
            category.Active = false;
            TempData["Message"] = "Category used by products or promotions. It has been deactivated.";
        }
        else { db.Categories.Remove(category); TempData["Message"] = "Category deleted."; }
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Categories));
    }
    [HttpPost] public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await db.Products.Include(p => p.Variants).SingleOrDefaultAsync(p => p.Id == id);
        if (product is null) return NotFound();
        var ids = product.Variants.Select(v => v.Id).ToList();
        if (await db.StockMovements.AnyAsync(m => ids.Contains(m.VariantId)) ||
            await db.OrderItems.AnyAsync(i => ids.Contains(i.VariantId)) || await db.CartItems.AnyAsync(i => ids.Contains(i.VariantId)))
        {
            product.Active = false;
            TempData["Message"] = "Product used in stock or orders. It has been deactivated.";
        }
        else { db.Products.Remove(product); TempData["Message"] = "Product deleted."; }
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Products));
    }
}
