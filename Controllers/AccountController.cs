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
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, AccountSession.CreatePrincipal(user));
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
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex))
        {
            // Another request may have registered this email after the first check.
            ModelState.AddModelError(nameof(input.Email), "此電子郵件已被註冊，請直接登入或使用其他電子郵件。");
            return View(input);
        }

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
            Phone = user.Phone,
            EditVersion = FormEditVersion.Profile(user)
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
        ModelState.Remove(nameof(input.Email));
        if (!AccountSession.MatchesPasswordVersion(User, user))
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        if (input.EditVersion != FormEditVersion.Profile(user))
            return ProfileConflict(user);

        // MVC converts whitespace-only strings to null; inspect the submitted values
        // so an attempted invalid change is not treated as an intentionally empty field.
        var rawNew = Request.Form[nameof(input.NewPassword)].ToString();
        var rawConfirm = Request.Form[nameof(input.ConfirmNewPassword)].ToString();
        if ((rawNew.Length > 0 && string.IsNullOrWhiteSpace(rawNew)) ||
            (rawConfirm.Length > 0 && string.IsNullOrWhiteSpace(rawConfirm)))
            ModelState.AddModelError(nameof(input.NewPassword), "新密碼與確認密碼不可只包含空白字元。");
        if (string.IsNullOrEmpty(input.NewPassword) && !string.IsNullOrEmpty(input.CurrentPassword))
            ModelState.AddModelError(nameof(input.NewPassword), "如要變更密碼，請填寫新密碼。");

        var changePassword = !string.IsNullOrEmpty(input.NewPassword);
        if (changePassword && (string.IsNullOrEmpty(input.CurrentPassword)
            || hasher.VerifyHashedPassword(user, user.PasswordHash, input.CurrentPassword) == PasswordVerificationResult.Failed))
            ModelState.AddModelError(nameof(input.CurrentPassword), "目前密碼不正確，請重新輸入。");
        if (!ModelState.IsValid) return View(input);

        var oldHash = user.PasswordHash;
        var newHash = changePassword ? hasher.HashPassword(user, input.NewPassword!) : oldHash;
        var name = input.Name.Trim();
        var phone = input.Phone?.Trim() ?? "";
        // Compare the persisted values atomically to close the read/write race.
        var oldName = user.Name;
        var oldPhone = user.Phone;
        var updated = await db.Users.Where(x => x.UserId == userId && x.IsActive && x.PasswordHash == oldHash
            && x.Name == oldName && x.Phone == oldPhone)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.Name, name)
                .SetProperty(x => x.Phone, phone).SetProperty(x => x.PasswordHash, newHash));
        if (updated == 0)
        {
            var current = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId);
            if (current is null || !current.IsActive || !AccountSession.MatchesPasswordVersion(User, current))
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return RedirectToAction("Login");
            }
            return ProfileConflict(current);
        }
        user.Name = name;
        user.Phone = phone;
        user.PasswordHash = newHash;

        // Keep this browser signed in with the new version; other cookies are rejected.
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, AccountSession.CreatePrincipal(user));

        TempData["ProfileSuccess"] = "個人資料已成功更新！";
        return RedirectToAction(nameof(Profile));
    }
    private IActionResult ProfileConflict(AppUser current)
    {
        ModelState.Clear();
        ModelState.AddModelError("", "個人資料已在其他分頁更新，已載入最新資料，請確認後再修改。");
        Response.StatusCode = 409;
        return View(nameof(Profile), new ProfileInput
        {
            Email = current.Email, Name = current.Name, Phone = current.Phone,
            EditVersion = FormEditVersion.Profile(current)
        });
    }

    [Authorize, HttpPost] public async Task<IActionResult> Logout()
    { await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme); return RedirectToAction("Index", "Camps"); }
    public IActionResult Denied() { Response.StatusCode = 403; return View(); }
}
