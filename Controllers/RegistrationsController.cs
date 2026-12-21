using System.Security.Claims;
using CampRegistration.Data;
using CampRegistration.Models;
using CampRegistration.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampRegistration.Controllers;

[Authorize(Roles = "Member")]
public class RegistrationsController(CampDbContext db) : Controller
{
    private int GetCurrentUserId()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idStr, out int id) ? id : 0;
    }

    // 1. 我的報名紀錄 (GET: /Registrations)
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        int userId = GetCurrentUserId();
        var list = await db.Registrations
            .AsNoTracking()
            .Include(x => x.Session)
                .ThenInclude(s => s.Camp)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.RegisteredAt)
            .ToListAsync();

        return View(list);
    }

    // 2. 線上報名表單 (GET: /Registrations/Create?sessionId=1)
    [Authorize(Roles = "Member")]
    [HttpGet]
    public async Task<IActionResult> Create(int sessionId)
    {
        int userId = GetCurrentUserId();
        var user = await db.Users.FindAsync(userId);
        if (user is null) return RedirectToAction("Login", "Account");

        var session = await db.CampSessions
            .Include(x => x.Camp)
            .Include(x => x.Registrations)
            .SingleOrDefaultAsync(x => x.SessionId == sessionId);

        if (session is null || !session.Camp.IsPublished || session.IsCancelled)
            return NotFound();

        if (DateTime.Now < session.RegistrationStart || DateTime.Now > session.RegistrationEnd)
        {
            TempData["Success"] = "目前非此場次的開放報名期間。";
            return RedirectToAction("Details", "Camps", new { id = session.CampId });
        }

        if (session.Registrations.Any(x => x.UserId == userId && x.Status is "Pending" or "Approved"))
        {
            TempData["Success"] = "您已報名過此場次，可於「我的報名」查看或修改資料。";
            return RedirectToAction(nameof(Index));
        }

        int used = session.Registrations.Count(x => x.Status is "Pending" or "Approved");
        if (used >= session.Capacity)
        {
            TempData["Success"] = "此場次名額已滿。";
            return RedirectToAction("Details", "Camps", new { id = session.CampId });
        }

        return View(new RegistrationInput
        {
            SessionId = session.SessionId,
            CampId = session.CampId,
            CampName = session.Camp.Name,
            CampLocation = session.Camp.Location,
            ActivityDate = session.ActivityDate,
            OfferVersion = FormEditVersion.RegistrationOffer(session),
            ContactName = user.Name,
            ContactPhone = user.Phone,
            ContactEmail = user.Email
        });
    }

    // 3. 送出線上報名 (POST: /Registrations/Create)
    [Authorize(Roles = "Member")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RegistrationInput input)
    {
        int userId = GetCurrentUserId();
        await using var transaction = await SessionWriteLock.AcquireAsync(db, input.SessionId);
        var session = await db.CampSessions
            .Include(x => x.Camp)
            .Include(x => x.Registrations)
            .SingleOrDefaultAsync(x => x.SessionId == input.SessionId);

        if (session is null || !session.Camp.IsPublished || session.IsCancelled)
            return NotFound();

        input.CampId = session.CampId;
        input.CampName = session.Camp.Name;
        input.CampLocation = session.Camp.Location;
        input.ActivityDate = session.ActivityDate;

        var currentOfferVersion = FormEditVersion.RegistrationOffer(session);
        if (input.OfferVersion != currentOfferVersion)
        {
            input.OfferVersion = currentOfferVersion;
            ModelState.Remove(nameof(input.OfferVersion));
            ModelState.AddModelError("", "活動資訊已更新，請確認最新的活動時間、地點與營隊資訊後，再次送出報名。");
            Response.StatusCode = 409;
        }

        if (DateTime.Now < session.RegistrationStart || DateTime.Now > session.RegistrationEnd)
            ModelState.AddModelError("", "目前非開放報名期間，無法送出報名。");

        if (session.Registrations.Any(x => x.UserId == userId && x.Status is "Pending" or "Approved"))
            ModelState.AddModelError("", "您已報名過此場次，請勿重複送出。");

        int used = session.Registrations.Count(x => x.Status is "Pending" or "Approved");
        if (used >= session.Capacity)
            ModelState.AddModelError("", "很抱歉，此場次名額剛剛已額滿。");

        if (!ModelState.IsValid) return View(input);

        var isRepeatApplication = await db.Registrations.AnyAsync(x => x.UserId == userId && x.SessionId == session.SessionId);
        var reg = new Registration
        {
            UserId = userId,
            SessionId = session.SessionId,
            Session = session,
            ContactName = input.ContactName.Trim(),
            ContactPhone = input.ContactPhone.Trim(),
            ContactEmail = input.ContactEmail.Trim(),
            RegisteredAt = DateTime.Now,
            Status = "Pending"
        };

        db.Registrations.Add(reg);
        RegistrationAudit.Add(db, reg, isRepeatApplication ? RegistrationAudit.ReRegistered : RegistrationAudit.Registered, User);
        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex) when (DatabaseErrors.IsUniqueViolation(ex))
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError("", "您已報名過此場次，請至「我的報名」查看紀錄。");
            return View(input);
        }

        TempData["Success"] = "報名已送出！目前狀態為「審核中」。";
        return RedirectToAction(nameof(Index));
    }

    // 4. 修改報名聯絡資料 (GET: /Registrations/Edit/5)
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        int userId = GetCurrentUserId();
        var reg = await db.Registrations
            .Include(x => x.Session)
                .ThenInclude(s => s.Camp)
            .SingleOrDefaultAsync(x => x.RegistrationId == id && x.UserId == userId);

        if (reg is null) return NotFound();

        if (reg.Status is not ("Pending" or "Approved") || reg.Session.IsCancelled || reg.Session.ActivityDate <= DateTime.Now)
        {
            TempData["Success"] = "此筆報名目前無法修改資料。";
            return RedirectToAction(nameof(Index));
        }

        return View(new RegistrationInput
        {
            SessionId = reg.SessionId,
            CampName = reg.Session.Camp.Name,
            CampLocation = reg.Session.Camp.Location,
            ActivityDate = reg.Session.ActivityDate,
            ContactName = reg.ContactName,
            ContactPhone = reg.ContactPhone,
            ContactEmail = reg.ContactEmail,
            EditVersion = FormEditVersion.Registration(reg)
        });
    }

    // 5. 儲存修改報名聯絡資料 (POST: /Registrations/Edit/5)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RegistrationInput input)
    {
        int userId = GetCurrentUserId();
        var sessionId = await db.Registrations.Where(x => x.RegistrationId == id && x.UserId == userId)
            .Select(x => (int?)x.SessionId).SingleOrDefaultAsync();
        if (sessionId is null) return NotFound();
        await using var transaction = await SessionWriteLock.AcquireAsync(db, sessionId.Value);
        var reg = await db.Registrations
            .Include(x => x.Session)
                .ThenInclude(s => s.Camp)
            .SingleOrDefaultAsync(x => x.RegistrationId == id && x.UserId == userId);

        if (reg is null) return NotFound();

        input.SessionId = reg.SessionId;
        input.CampName = reg.Session.Camp.Name;
        input.CampLocation = reg.Session.Camp.Location;
        input.ActivityDate = reg.Session.ActivityDate;

        if (reg.Status is not ("Pending" or "Approved") || reg.Session.IsCancelled || reg.Session.ActivityDate <= DateTime.Now)
            ModelState.AddModelError("", "此筆報名目前無法修改資料。");

        if (input.EditVersion != FormEditVersion.Registration(reg))
        {
            ModelState.Clear();
            ModelState.AddModelError("", "報名資料已在其他分頁更新，已載入最新資料，請確認後再修改。");
            if (reg.Status is not ("Pending" or "Approved") || reg.Session.IsCancelled || reg.Session.ActivityDate <= DateTime.Now)
                ModelState.AddModelError("", "此筆報名目前無法修改資料。");
            input.ContactName = reg.ContactName;
            input.ContactPhone = reg.ContactPhone;
            input.ContactEmail = reg.ContactEmail;
            input.EditVersion = FormEditVersion.Registration(reg);
            Response.StatusCode = 409;
            return View(input);
        }
        if (!ModelState.IsValid) return View(input);

        var before = RegistrationAudit.CaptureContact(reg);
        reg.ContactName = input.ContactName.Trim();
        reg.ContactPhone = input.ContactPhone.Trim();
        reg.ContactEmail = input.ContactEmail.Trim();
        if (before != RegistrationAudit.CaptureContact(reg))
            RegistrationAudit.Add(db, reg, RegistrationAudit.ContactUpdated, User, reg.Status, before);

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = "已更新報名聯絡資料。";
        return RedirectToAction(nameof(Index));
    }

    // 6. 取消報名 (POST: /Registrations/Cancel/5)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        int userId = GetCurrentUserId();
        var sessionId = await db.Registrations.Where(x => x.RegistrationId == id && x.UserId == userId)
            .Select(x => (int?)x.SessionId).SingleOrDefaultAsync();
        if (sessionId is null) return NotFound();
        await using var transaction = await SessionWriteLock.AcquireAsync(db, sessionId.Value);
        var reg = await db.Registrations
            .Include(x => x.Session)
                .ThenInclude(s => s.Camp)
            .SingleOrDefaultAsync(x => x.RegistrationId == id && x.UserId == userId);

        if (reg is null) return NotFound();

        if (reg.Status is ("Pending" or "Approved") && !reg.Session.IsCancelled && reg.Session.ActivityDate > DateTime.Now)
        {
            var previousStatus = reg.Status;
            reg.Status = "Cancelled";
            RegistrationAudit.Add(db, reg, RegistrationAudit.MemberCancelled, User, previousStatus);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = "已取消該場次報名，名額已釋出。";
        }
        else
        {
            TempData["Success"] = "此筆報名狀態無法取消。";
        }

        return RedirectToAction(nameof(Index));
    }
}
