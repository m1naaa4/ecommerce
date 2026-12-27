using FashionStore.Core;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FashionStore.Data;

public static class StoreSeed
{
    public static async Task EnsureCollectionExtras(ApplicationDbContext db)
    {
        if (!await db.Promotions.AnyAsync(p => p.Code == "STYLE15"))
            db.Promotions.Add(new Promotion { Name = "New collection welcome", Code = "STYLE15", Kind = PromotionKind.Code,
                Amount = 15, Active = true, Starts = DateTime.UtcNow.Date.AddDays(-1), Ends = DateTime.UtcNow.Date.AddYears(1) });
        var shoes = await db.Categories.SingleOrDefaultAsync(c => c.Name == "Shoes");
        if (shoes != null)
        {
            foreach (var item in new[] {
                ("Petrol Leather Derby", "Petrol", "1560343090-f0409e92791a", 79.99m),
                ("Apricot Court Sneakers", "White / Apricot", "1600185365926-3a2ce3cdb9eb", 69.99m) })
            {
                if (await db.Products.AnyAsync(p => p.Name == item.Item1)) continue;
                var p = new Product { Name = item.Item1, CategoryId = shoes.Id, Price = item.Item4,
                    Description = $"A contemporary {item.Item2.ToLowerInvariant()} shoe with lace-up fastening and a comfortable everyday finish." };
                p.Images.Add(new ProductImage { Url = $"https://images.unsplash.com/photo-{item.Item3}?auto=format&fit=crop&w=1000&q=85" });
                foreach (var size in new[] { "36", "37", "38", "39", "40" })
                    p.Variants.Add(new ProductVariant { Size = size, Color = item.Item2, Stock = 10, Sku = $"SHOE-{item.Item3[..6]}-{size}" });
                db.Products.Add(p);
            }
        }
        foreach (var name in new[] { "Relaxed Cotton Shirt", "Sculpted Blazer", "Satin Midi Dress" })
        {
            var product = await db.Products.Include(p => p.Variants).SingleOrDefaultAsync(p => p.Name == name);
            if (product is null) continue;
            foreach (var color in new[] { "Cream", "Taupe" })
            foreach (var size in new[] { "XS", "S", "M", "L" })
            {
                if (product.Variants.Any(v => v.Size == size && v.Color == color)) continue;
                product.Variants.Add(new ProductVariant { Size = size, Color = color, Stock = 8, Sku = $"COL-{product.Id}-{color}-{size}" });
            }
        }
        await db.SaveChangesAsync();
    }
    private static readonly Dictionary<string, string> Descriptions = new()
    {
        ["Relaxed Cotton Shirt"] = "A relaxed blue cotton shirt with a pointed collar, button cuffs and an easy, slightly oversized fit.",
        ["Sculpted Blazer"] = "A softly structured beige blazer with a clean lapel, long sleeves and a contemporary oversized silhouette.",
        ["Straight Leg Denim"] = "Classic light-wash denim with a high waist, straight leg and five-pocket construction.",
        ["Soft Rib Knit"] = "A soft oatmeal knit with an open texture, relaxed shoulders and a roomy V-neck.",
        ["Everyday Cotton Tee"] = "An easy white cotton T-shirt with a crew neckline and relaxed short sleeves.",
        ["Tailored Wide Leg Trousers"] = "Fluid beige wide-leg trousers with a clean waistband and a full-length tailored silhouette.",
        ["Satin Midi Dress"] = "A sleek black satin dress with a softly draped finish and an elegant midi silhouette.",
        ["Pleated Satin Skirt"] = "A blue satin skirt with fine pleats and a fluid finish that moves with every step.",
        ["Cropped Utility Jacket"] = "A cropped rust-toned utility jacket with a front zip, ribbed collar and relaxed sleeves.",
        ["Croc-Effect Shoulder Bag"] = "A compact tan shoulder bag with a structured shape and textured croc-effect finish.",
        ["Canvas Low-top Sneakers"] = "White canvas low-tops with lace-up fastening, a rubber sole and a graphic accent.",
        ["Everyday Sunglasses"] = "Statement sunglasses with dark lenses and a sculptural frame for a polished everyday look."
    };
    public static async Task EnsureAdmin(UserManager<ApplicationUser> users, string email, string password)
    {
        var existing = await users.FindByEmailAsync(email);
        if (existing != null)
        {
            if (!await users.IsInRoleAsync(existing, "Admin"))
                throw new InvalidOperationException("The configured administrator email already belongs to a non-admin account.");
            return;
        }
        var user = new ApplicationUser { UserName = email, Email = email, FirstName = "Store", LastName = "Administrator" };
        Ensure(await users.CreateAsync(user, password));
        Ensure(await users.AddToRoleAsync(user, "Admin"));
    }
    public static async Task Initialize(ApplicationDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles, bool demoAccounts)
    {
        foreach (var role in new[] { "Client", "Admin" })
            if (!await roles.RoleExistsAsync(role)) Ensure(await roles.CreateAsync(new IdentityRole(role)));
        if (demoAccounts)
        {
            await Account("admin@fashionstore.test", "Admin", "FashionStore!2026");
            await Account("client@fashionstore.test", "Client", "FashionStore!2026");
            await UpgradeDemoCatalog(db);
            foreach (var product in await db.Products.Where(p => p.Description.Contains("A considered everyday piece with a clean silhouette and an effortless finish.")).ToListAsync())
                if (Descriptions.TryGetValue(product.Name, out var description)) product.Description = description;
            await db.SaveChangesAsync();
        }
        if (await db.Categories.AnyAsync()) return;
        var categories = new[] { "Clothing", "Shoes", "Accessories" }.Select(n => new Category { Name = n }).ToList();
        db.Categories.AddRange(categories);
        await db.SaveChangesAsync();
        db.Promotions.Add(new Promotion { Name = "City footwear edit", Kind = PromotionKind.Category,
            CategoryId = categories[1].Id, Amount = 10, Active = true,
            Starts = DateTime.UtcNow.Date.AddDays(-1), Ends = DateTime.UtcNow.Date.AddMonths(3) });
        var items = new (string Name, int Category, decimal Price, string Photo, string Color, bool Best)[]
        {
            ("Relaxed Cotton Shirt",0,35.99m,"1596755094514-f87e34085b2c","Blue",true),
            ("Sculpted Blazer",0,89.99m,"1625519205691-1b6b7b24622e","Beige",true),
            ("Straight Leg Denim",0,49.99m,"1577210897949-1f56f943bf82","Blue",true),
            ("Soft Rib Knit",0,39.99m,"1434389677669-e08b4cac3105","Oat",false),
            ("Everyday Cotton Tee",0,19.99m,"1616006897093-5e4635c0de35","White",false),
            ("Tailored Wide Leg Trousers",0,54.99m,"1789110853687-71692f0e86be","Beige",false),
            ("Satin Midi Dress",0,69.99m,"1796039430529-3e2f265f7c41","Black",true),
            ("Pleated Satin Skirt",0,44.99m,"1577908143141-af8a2f4d1827","Blue",false),
            ("Cropped Utility Jacket",0,64.99m,"1591047139829-d91aecb6caea","Rust",false),
            ("Croc-Effect Shoulder Bag",2,59.99m,"1594633313593-bab3825d0caf","Tan",true),
            ("Canvas Low-top Sneakers",1,74.99m,"1542280756-74b2f55e73ab","White",false),
            ("Everyday Sunglasses",2,24.99m,"1575633596232-b768665ea397","Black",false)
        };
        foreach (var item in items)
        {
            var product = new Product { Name = item.Name, CategoryId = categories[item.Category].Id, Price = item.Price,
                BestSeller = item.Best, Description = Descriptions[item.Name] };
            product.Images.Add(new ProductImage { Url = $"https://images.unsplash.com/photo-{item.Photo}?auto=format&fit=crop&w=1000&q=85" });
            foreach (var color in new[] { item.Color, item.Color == "Black" ? "Oat" : "Black" })
                foreach (var size in (item.Category == 0 ? new[] { "XS", "S", "M", "L" } : item.Category == 1 ? new[] { "36", "37", "38", "39" } : new[] { "One size" }))
                    product.Variants.Add(new ProductVariant { Size = size, Color = color,
                        Sku = $"FS-{db.Products.Local.Count + 1:D3}-{color}-{size.Replace(" ", "")}", Stock = 12 });
            db.Products.Add(product);
        }
        await db.SaveChangesAsync();
        var variants = await db.ProductVariants.ToListAsync();
        db.StockMovements.AddRange(variants.Select(v => new StockMovement { VariantId = v.Id, Delta = v.Stock, Reason = "Seed inventory" }));
        await db.SaveChangesAsync();
        async Task Account(string email, string role, string password)
        {
            var u = await users.FindByEmailAsync(email);
            if (u is null)
            {
                u = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FirstName = role, LastName = "Demo" };
                Ensure(await users.CreateAsync(u, password));
            }
            if (!await users.IsInRoleAsync(u, role)) Ensure(await users.AddToRoleAsync(u, role));
            if (role == "Client" && !await db.Addresses.AnyAsync(a => a.UserId == u.Id))
            {
                db.Addresses.Add(new Address { UserId = u.Id, Line = "12 Rue du Commerce", City = "Paris", PostalCode = "75015", Country = "France" });
                await db.SaveChangesAsync();
            }
        }
    }
    private static async Task UpgradeDemoCatalog(ApplicationDbContext db)
    {
        var changes = new (string OldName, string OldPhoto, string Name, string Photo, string Color)[]
        {
            ("Relaxed Cotton Shirt", "1596755094514-f87e34085b2c", "Relaxed Cotton Shirt", "1596755094514-f87e34085b2c", "Blue"),
            ("Sculpted Wool Blazer", "1591047139829-d91aecb6caea", "Sculpted Blazer", "1625519205691-1b6b7b24622e", "Beige"),
            ("Straight Leg Denim", "1542272604-787c3835535d", "Straight Leg Denim", "1577210897949-1f56f943bf82", "Blue"),
            ("Soft Rib Knit", "1434389677669-e08b4cac3105", "Soft Rib Knit", "1434389677669-e08b4cac3105", "Oat"),
            ("Everyday Cotton Tee", "1521572163474-6864f9cf17ab", "Everyday Cotton Tee", "1616006897093-5e4635c0de35", "White"),
            ("Tailored Wide Trousers", "1473966968600-fa801b869a1a", "Tailored Wide Leg Trousers", "1789110853687-71692f0e86be", "Beige"),
            ("Tailored Straight Trousers", "1594633312681-425c7b97ccd1", "Tailored Wide Leg Trousers", "1789110853687-71692f0e86be", "Beige"),
            ("Draped Midi Dress", "1539008835657-9e8e9680c956", "Satin Midi Dress", "1796039430529-3e2f265f7c41", "Black"),
            ("Satin Slip Skirt", "1583496661160-fb5886a0aaaa", "Pleated Satin Skirt", "1577908143141-af8a2f4d1827", "Blue"),
            ("Boxy Denim Jacket", "1576871337632-b9aef4c17ab9", "Cropped Utility Jacket", "1591047139829-d91aecb6caea", "Rust"),
            ("Minimal Leather Tote", "1548036328-c9fa89d128fa", "Croc-Effect Shoulder Bag", "1594633313593-bab3825d0caf", "Tan"),
            ("City Leather Sneakers", "1549298916-b41d501d3772", "Canvas Low-top Sneakers", "1542280756-74b2f55e73ab", "White"),
            ("Everyday Sunglasses", "1511499767150-a48a237f0083", "Everyday Sunglasses", "1575633596232-b768665ea397", "Black")
        };
        foreach (var change in changes)
        {
            var product = await db.Products.Include(p => p.Images).Include(p => p.Variants)
                .SingleOrDefaultAsync(p => p.Name == change.OldName && p.Images.Any(i => i.Url.StartsWith("https://images.unsplash.com/photo-" + change.OldPhoto)));
            var oldColor = change.OldName switch {
                "Relaxed Cotton Shirt" => "ivory", "Sculpted Wool Blazer" => "charcoal",
                "Straight Leg Denim" => "blue", "Soft Rib Knit" => "oat", "Everyday Cotton Tee" => "white",
                "Tailored Wide Trousers" => "black", "Tailored Straight Trousers" => "rose", "Draped Midi Dress" => "black", "Satin Slip Skirt" => "champagne",
                "Boxy Denim Jacket" => "blue", "Minimal Leather Tote" => "tan", "City Leather Sneakers" => "white",
                _ => "black"
            };
            if (product is null || !product.Description.StartsWith($"{change.OldName} in {oldColor}.")) continue;
            product.Name = change.Name;
            product.Description = $"{change.Name} in {change.Color.ToLowerInvariant()}. A considered everyday piece with a clean silhouette and an effortless finish.";
            foreach (var image in product.Images.Where(i => i.Url.StartsWith("https://images.unsplash.com/photo-" + change.OldPhoto)))
                image.Url = $"https://images.unsplash.com/photo-{change.Photo}?auto=format&fit=crop&w=1000&q=85";
            foreach (var variant in product.Variants.Where(v => v.Color.Equals(oldColor, StringComparison.OrdinalIgnoreCase))) variant.Color = change.Color;
        }
        await db.SaveChangesAsync();
    }
    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
