using System.Security.Claims;
using CampRegistration.Data;
using CampRegistration.Models;
using CampRegistration.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CampRegistration.Controllers;
public class AccountController(CampDbContext db, IPasswordHasher<AppUser> hasher) : Controller
{
    [HttpGet] public IActionResult Login(string? returnUrl = null) => View(new LoginInput { ReturnUrl = returnUrl });
    [HttpPost] public async Task<IActionResult> Login(LoginInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == input.Email.Trim().ToLowerInvariant() && x.IsActive);
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, input.Password) == PasswordVerificationResult.Failed)
        { ModelState.AddModelError("", "電子郵件或密碼錯誤。"); return View(input); }
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()), new Claim(ClaimTypes.Name, user.Name), new Claim(ClaimTypes.Role, user.Role) }, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        if (Url.IsLocalUrl(input.ReturnUrl)) return LocalRedirect(input.ReturnUrl!);
        return user.Role == "Admin" ? RedirectToAction("Index", "AdminCamps") : RedirectToAction("Index", "Camps");
    }
    [HttpGet]
    public IActionResult Register() => View(new RegisterInput());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterInput input)
    {
        if (!ModelState.IsValid) return View(input);

        var normalizedEmail = input.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(x => x.Email == normalizedEmail))
        {
            ModelState.AddModelError("Email", "此電子郵件已被註冊。");
            return View(input);
        }

        var user = new AppUser
        {
            Name = input.Name.Trim(),
            Email = normalizedEmail,
            Phone = input.Phone?.Trim() ?? "",
            Role = "Member",
            IsActive = true
        };
        user.PasswordHash = hasher.HashPassword(user, input.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        TempData["RegisterSuccess"] = "註冊成功！請使用剛建立的帳號密碼登入。";
        return RedirectToAction("Login", "Account");
    }
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out int userId)) return RedirectToAction("Login");

        var user = await db.Users.FindAsync(userId);
        if (user is null || !user.IsActive)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        return View(new ProfileInput
        {
            Email = user.Email,
            Name = user.Name,
            Phone = user.Phone
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileInput input)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userIdStr, out int userId)) return RedirectToAction("Login");

        var user = await db.Users.FindAsync(userId);
        if (user is null || !user.IsActive)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        input.Email = user.Email;
        if (!ModelState.IsValid) return View(input);

        user.Name = input.Name.Trim();
        user.Phone = input.Phone?.Trim() ?? "";

        if (!string.IsNullOrWhiteSpace(input.NewPassword))
        {
            user.PasswordHash = hasher.HashPassword(user, input.NewPassword);
        }

        await db.SaveChangesAsync();

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.Role)
        }, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        TempData["ProfileSuccess"] = "個人資料已成功更新！";
        return RedirectToAction(nameof(Profile));
    }
    [Authorize, HttpPost] public async Task<IActionResult> Logout()
    { await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme); return RedirectToAction("Index", "Camps"); }
    public IActionResult Denied() { Response.StatusCode = 403; return View(); }
}
