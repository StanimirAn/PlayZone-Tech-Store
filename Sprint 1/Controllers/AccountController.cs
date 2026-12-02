using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SprintOneStore.Models;

namespace SprintOneStore.Controllers;

public sealed class AccountController(UserManager<User> users, SignInManager<User> signIn) : Controller
{
    [HttpGet]
    public IActionResult Register(string? returnUrl = null) { ViewBag.ReturnUrl = returnUrl; return View(); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid) return View(model);
        var user = new User { UserName = model.Email.Trim(), Email = model.Email.Trim(), DisplayName = model.DisplayName.Trim(), EmailConfirmed = false };
        var result = await users.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            var role = await users.AddToRoleAsync(user, "Customer");
            if (!role.Succeeded)
            {
                await users.DeleteAsync(user);
                foreach (var error in role.Errors) ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }
            await signIn.SignInAsync(user, isPersistent: false);
            return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction("Index", "Products");
        }
        foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
        return View(model);
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) { ViewBag.ReturnUrl = returnUrl; return View(); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid) return View(model);
        var result = await signIn.PasswordSignInAsync(model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded) return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction("Index", "Products");
        ModelState.AddModelError(string.Empty, result.IsLockedOut ? "Account is temporarily locked. Try again later." : "Email or password is incorrect.");
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
