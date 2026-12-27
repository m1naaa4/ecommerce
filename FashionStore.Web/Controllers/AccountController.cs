using FashionStore.Core;
using FashionStore.Data;
using FashionStore.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FashionStore.Web.Controllers;

public class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
    ApplicationDbContext db) : Controller
{
    [AllowAnonymous] public IActionResult Login(string? returnUrl, bool choose = false, string? mode = null) =>
        View(new LoginModel { ReturnUrl = returnUrl, ChooseRole = choose, Mode = mode == "admin" && choose ? "admin" : "client" });
    [HttpPost, AllowAnonymous] public async Task<IActionResult> Login(LoginModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await signIn.PasswordSignInAsync(model.Email.Trim(), model.Password, false, true);
        if (!result.Succeeded) { ModelState.AddModelError("", "Invalid credentials or account locked."); return View(model); }
        var user = await users.FindByEmailAsync(model.Email.Trim());
        var admin = user != null && await users.IsInRoleAsync(user, "Admin");
        if ((model.Mode == "admin" && (!model.ChooseRole || !admin)) || (admin && model.Mode != "admin"))
        {
            await signIn.SignOutAsync();
            ModelState.AddModelError("", "Please select the account type matching your credentials.");
            return View(model);
        }
        if (admin)
            return RedirectToAction("Index", "Store", new { area = "Admin" });
        return LocalRedirect(Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl! : "/");
    }
    [AllowAnonymous] public IActionResult Register() => View(new RegisterModel());
    [HttpPost, AllowAnonymous] public async Task<IActionResult> Register(RegisterModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var u = new ApplicationUser { UserName = model.Email.Trim(), Email = model.Email.Trim(), FirstName = model.FirstName, LastName = model.LastName };
        var result = await users.CreateAsync(u, model.Password);
        if (result.Succeeded)
        {
            await users.AddToRoleAsync(u, "Client");
            await signIn.SignInAsync(u, false);
            return RedirectToAction(nameof(Profile));
        }
        foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
        return View(model);
    }
    [Authorize, HttpPost] public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
    [Authorize] public async Task<IActionResult> Profile()
    {
        var u = await users.GetUserAsync(User);
        if (u is null) return Challenge();
        ViewBag.Addresses = await db.Addresses.Where(a => a.UserId == u.Id).ToListAsync();
        return View(new ProfileModel { FirstName = u.FirstName, LastName = u.LastName });
    }
    [Authorize, HttpPost] public async Task<IActionResult> Profile(ProfileModel model)
    {
        var u = await users.GetUserAsync(User);
        if (u is null) return Challenge();
        if (ModelState.IsValid)
        {
            u.FirstName = model.FirstName; u.LastName = model.LastName;
            var result = await users.UpdateAsync(u);
            if (result.Succeeded) { TempData["Message"] = "Profile updated."; return RedirectToAction(nameof(Profile)); }
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
        }
        ViewBag.Addresses = await db.Addresses.Where(a => a.UserId == u.Id).ToListAsync();
        return View(model);
    }
    [Authorize, HttpPost] public async Task<IActionResult> Address(AddressModel model)
    {
        if (!ModelState.IsValid) { TempData["Message"] = "Complete all address fields."; return RedirectToAction(nameof(Profile)); }
        var id = users.GetUserId(User)!;
        if (model.Id == 0) db.Addresses.Add(new Address { UserId = id, Line = model.Line, City = model.City, PostalCode = model.PostalCode, Country = model.Country });
        else
        {
            var a = await db.Addresses.SingleOrDefaultAsync(a => a.Id == model.Id && a.UserId == id);
            if (a is null) return NotFound();
            a.Line = model.Line; a.City = model.City; a.PostalCode = model.PostalCode; a.Country = model.Country;
        }
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Profile));
    }
    [Authorize, HttpPost] public async Task<IActionResult> DeleteAddress(int id)
    {
        var a = await db.Addresses.SingleOrDefaultAsync(a => a.Id == id && a.UserId == users.GetUserId(User));
        if (a is null) return NotFound();
        db.Addresses.Remove(a); await db.SaveChangesAsync(); return RedirectToAction(nameof(Profile));
    }
    [Authorize, HttpPost] public async Task<IActionResult> Password(string current, string next)
    {
        var u = await users.GetUserAsync(User);
        if (u is null) return Challenge();
        var result = await users.ChangePasswordAsync(u, current, next);
        TempData["Message"] = result.Succeeded ? "Password updated." : string.Join(" ", result.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Profile));
    }
    public IActionResult Denied() => StatusCode(StatusCodes.Status403Forbidden, "Access denied.");
}
