using CampRegistration.Data;
using CampRegistration.Models;
using CampRegistration.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CampRegistration.Controllers;
[Authorize(Roles = "Admin")]
public class AdminCampsController(CampDbContext db) : Controller
{
    public async Task<IActionResult> Index(string status = "all")
    {
        ViewBag.Status = status;
        var q = db.Camps.AsNoTracking().Include(x => x.Sessions).AsQueryable();
        if (status == "published") q = q.Where(x => x.IsPublished);
        if (status == "archived") q = q.Where(x => !x.IsPublished);
        return View(await q.OrderByDescending(x => x.CampId).ToListAsync());
    }
    public async Task<IActionResult> Details(int id)
    {
        var camp = await db.Camps.AsNoTracking().Include(x => x.Sessions).ThenInclude(x => x.Registrations).SingleOrDefaultAsync(x => x.CampId == id);
        return camp is null ? NotFound() : View(camp);
    }
    [HttpGet] public IActionResult Create() => View(new CampInput());
    [HttpPost] public async Task<IActionResult> Create(CampInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var camp = new Camp { Name = input.Name.Trim(), Location = input.Location.Trim(), Description = input.Description.Trim(), IsPublished = input.IsPublished };
        db.Camps.Add(camp); await db.SaveChangesAsync();
        TempData["Success"] = "已新增營隊資料。";
        return RedirectToAction(nameof(Details), new { id = camp.CampId });
    }
    [HttpGet] public async Task<IActionResult> Edit(int id)
    {
        var camp = await db.Camps.FindAsync(id);
        if (camp is null) return NotFound();
        return View(new CampInput { Name = camp.Name, Location = camp.Location, Description = camp.Description, IsPublished = camp.IsPublished, Version = camp.Version });
    }
    [HttpPost] public async Task<IActionResult> Edit(int id, CampInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var camp = await db.Camps.FindAsync(id);
        if (camp is null) return NotFound();
        db.Entry(camp).Property(x => x.Version).OriginalValue = input.Version;
        camp.Name = input.Name.Trim(); camp.Location = input.Location.Trim(); camp.Description = input.Description.Trim(); camp.IsPublished = input.IsPublished; camp.Version = input.Version + 1;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { Response.StatusCode = 409; ModelState.AddModelError("", "資料已由其他操作更新，請返回列表重新開啟後編輯。"); return View(input); }
        TempData["Success"] = "已儲存營隊修改。";
        return RedirectToAction(nameof(Details), new { id });
    }
    [HttpGet] public async Task<IActionResult> Archive(int id)
    {
        var camp = await db.Camps.AsNoTracking().Include(x => x.Sessions).SingleOrDefaultAsync(x => x.CampId == id);
        return camp is null ? NotFound() : View(camp);
    }
    [HttpPost, ActionName("Archive")] public async Task<IActionResult> ArchiveConfirmed(int id, int version)
    {
        var camp = await db.Camps.FindAsync(id);
        if (camp is null) return NotFound();
        if (camp.Version != version) return Conflict("資料已更新，請回到列表重新操作。");
        if (!camp.IsPublished) { TempData["Success"] = "此營隊已下架，歷史資料仍保留。"; return RedirectToAction(nameof(Index)); }
        camp.IsPublished = false; camp.Version++;
        try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { return Conflict("資料已更新，請重新操作。"); }
        TempData["Success"] = "已下架營隊；場次及歷史報名紀錄保留。";
        return RedirectToAction(nameof(Index), new { status = "archived" });
    }
    // 1. 新增場次 (GET)
    [HttpGet]
    public async Task<IActionResult> CreateSession(int campId)
    {
        var camp = await db.Camps.FindAsync(campId);
        if (camp is null) return NotFound();

        return View(new SessionInput
        {
            CampId = camp.CampId,
            CampName = camp.Name
        });
    }

    // 2. 新增場次 (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSession(SessionInput input)
    {
        var camp = await db.Camps.FindAsync(input.CampId);
        if (camp is null) return NotFound();
        input.CampName = camp.Name;

        if (input.RegistrationEnd <= input.RegistrationStart)
            ModelState.AddModelError("RegistrationEnd", "報名截止時間必須晚於報名開始時間。");

        if (input.ActivityDate < input.RegistrationEnd)
            ModelState.AddModelError("ActivityDate", "活動日期時間不可早於報名截止時間。");
        if (input.ActivityDate <= DateTime.Now)
            ModelState.AddModelError("ActivityDate", "活動日期時間必須晚於目前時間。");

        if (!ModelState.IsValid) return View(input);

        var session = new CampSession
        {
            CampId = input.CampId,
            ActivityDate = input.ActivityDate,
            RegistrationStart = input.RegistrationStart,
            RegistrationEnd = input.RegistrationEnd,
            Capacity = input.Capacity,
            IsCancelled = false
        };

        db.CampSessions.Add(session);
        await db.SaveChangesAsync();

        TempData["Success"] = "已新增營隊場次。";
        return RedirectToAction(nameof(Details), new { id = input.CampId });
    }

    // 3. 修改場次 (GET)
    [HttpGet]
    public async Task<IActionResult> EditSession(int id)
    {
        var session = await db.CampSessions.Include(x => x.Camp).SingleOrDefaultAsync(x => x.SessionId == id);
        if (session is null) return NotFound();
        if (session.IsCancelled) return Conflict("場次已取消，無法再修改。");
        if (session.ActivityDate <= DateTime.Now) return Conflict("活動已開始，無法再修改場次。");
        return View(new SessionInput
        {
            CampId = session.CampId,
            CampName = session.Camp.Name,
            ActivityDate = session.ActivityDate,
            RegistrationStart = session.RegistrationStart,
            RegistrationEnd = session.RegistrationEnd,
            Capacity = session.Capacity,
            EditVersion = SessionEditVersion.Get(session)
        });
    }

    // 4. 修改場次 (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSession(int id, SessionInput input)
    {
        await using var transaction = await SessionWriteLock.AcquireAsync(db, id);
        var session = await db.CampSessions
            .Include(x => x.Camp)
            .Include(x => x.Registrations)
            .SingleOrDefaultAsync(x => x.SessionId == id);

        if (session is null) return NotFound();
        if (session.IsCancelled) return Conflict("場次已取消，無法再修改。");
        if (session.ActivityDate <= DateTime.Now) return Conflict("活動已開始，無法再修改場次。");
        input.CampId = session.CampId;
        input.CampName = session.Camp.Name;

        if (input.EditVersion != SessionEditVersion.Get(session))
        {
            Response.StatusCode = 409;
            ModelState.AddModelError("", "場次已被其他操作更新，請重新載入最新資料後再編輯。");
            return View(input);
        }

        if (input.RegistrationEnd <= input.RegistrationStart)
            ModelState.AddModelError("RegistrationEnd", "報名截止時間必須晚於報名開始時間。");

        if (input.ActivityDate < input.RegistrationEnd)
            ModelState.AddModelError("ActivityDate", "活動日期時間不可早於報名截止時間。");
        if (input.ActivityDate <= DateTime.Now)
            ModelState.AddModelError("ActivityDate", "活動日期時間必須晚於目前時間。");

        // 已更新為只計算有效狀態（Pending 與 Approved）
        var activeCount = session.Registrations.Count(x => x.Status is "Pending" or "Approved");
        if (input.Capacity < activeCount)
            ModelState.AddModelError("Capacity", $"名額上限不可小於目前有效報名人數（{activeCount} 人）。");

        if (!ModelState.IsValid) return View(input);

        session.ActivityDate = input.ActivityDate;
        session.RegistrationStart = input.RegistrationStart;
        session.RegistrationEnd = input.RegistrationEnd;
        session.Capacity = input.Capacity;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = "已更新場次資料。";
        return RedirectToAction(nameof(Details), new { id = session.CampId });
    }

    // 5. 取消場次 (POST)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelSession(int id)
    {
        await using var transaction = await SessionWriteLock.AcquireAsync(db, id);
        var session = await db.CampSessions.Include(x => x.Camp)
            .Include(x => x.Registrations.Where(r => r.Status == "Pending" || r.Status == "Approved"))
            .SingleOrDefaultAsync(x => x.SessionId == id);
        if (session is null) return NotFound();

        if (!session.IsCancelled)
        {
            if (session.ActivityDate <= DateTime.Now)
            {
                TempData["Success"] = "活動已開始，無法取消場次。";
                return RedirectToAction(nameof(Details), new { id = session.CampId });
            }
            session.IsCancelled = true;
            foreach (var registration in session.Registrations)
                RegistrationAudit.Add(db, registration, RegistrationAudit.SessionCancelled, User, registration.Status);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = "已取消該場次（歷史報名紀錄已保留）。";
        }

        return RedirectToAction(nameof(Details), new { id = session.CampId });
    }
    // 6. 後台報名查詢 (GET: /AdminCamps/Registrations?campId=1&sessionId=2&status=Pending)
    [HttpGet]
    public async Task<IActionResult> Registrations(int? campId, int? sessionId, string status = "all")
    {
        ViewBag.SelectedCampId = campId;
        ViewBag.SelectedSessionId = sessionId;
        ViewBag.SelectedStatus = status;

        // 提供下拉選單資料（營隊與場次）
        ViewBag.Camps = await db.Camps
            .AsNoTracking()
            .OrderByDescending(x => x.CampId)
            .ToListAsync();

        var sessionsQuery = db.CampSessions
            .AsNoTracking()
            .Include(x => x.Camp)
            .AsQueryable();

        if (campId.HasValue)
            sessionsQuery = sessionsQuery.Where(x => x.CampId == campId.Value);

        ViewBag.Sessions = await sessionsQuery
            .OrderBy(x => x.ActivityDate)
            .ToListAsync();

        // 查詢報名名單
        var q = db.Registrations
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Session)
                .ThenInclude(s => s.Camp)
            .AsQueryable();

        if (campId.HasValue)
            q = q.Where(x => x.Session.CampId == campId.Value);

        if (sessionId.HasValue)
            q = q.Where(x => x.SessionId == sessionId.Value);

        var now = DateTime.Now;
        if (status == "SessionCancelled")
            q = q.Where(x => x.Session.IsCancelled);
        else if (status == "Pending")
            q = q.Where(x => !x.Session.IsCancelled && x.Status == "Pending" && x.Session.ActivityDate > now);
        else if (status == "ReviewExpired")
            q = q.Where(x => !x.Session.IsCancelled && x.Status == "Pending" && x.Session.ActivityDate <= now);
        else if (status == "Approved")
            q = q.Where(x => !x.Session.IsCancelled && x.Status == status);
        else if (status != "all")
            q = q.Where(x => x.Status == status);

        var list = await q
            .OrderByDescending(x => x.RegisteredAt)
            .ToListAsync();

        return View(nameof(Registrations), list);
    }

    // 7. 報名審核：核准或駁回 (POST: /AdminCamps/ReviewRegistration)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewRegistration(int id, string decision, int? campId, int? sessionId, string status = "all", string? reviewVersion = null)
    {
        if (decision is not ("Approved" or "Rejected"))
            return BadRequest("無效的審核結果。");

        var sessionIdForReview = await db.Registrations.Where(x => x.RegistrationId == id)
            .Select(x => (int?)x.SessionId).SingleOrDefaultAsync();
        if (sessionIdForReview is null) return NotFound();
        await using var transaction = await SessionWriteLock.AcquireAsync(db, sessionIdForReview.Value);
        var reg = await db.Registrations
            .Include(x => x.User)
            .Include(x => x.Session)
                .ThenInclude(s => s.Camp)
            .SingleOrDefaultAsync(x => x.RegistrationId == id);

        if (reg is null) return NotFound();

        if (reg.Status != "Pending")
        {
            TempData["Success"] = "此筆報名目前非「審核中」狀態，無法重複審核。";
            return RedirectToAction(nameof(Registrations), new { campId, sessionId, status });
        }

        if (reg.Session.IsCancelled)
        {
            TempData["Success"] = "該場次已取消，無法再審核報名。";
            return RedirectToAction(nameof(Registrations), new { campId, sessionId, status });
        }

        if (reg.Session.ActivityDate <= DateTime.Now)
        {
            TempData["Success"] = "活動已開始，無法再審核報名。";
            return RedirectToAction(nameof(Registrations), new { campId, sessionId, status });
        }
        if (reviewVersion != FormEditVersion.RegistrationReview(reg))
        {
            // Release this session's lock before loading the full report.
            await transaction.RollbackAsync();
            Response.StatusCode = 409;
            ViewData["Warning"] = "報名資料或活動資訊已更新，請先確認下方最新的報名與場次內容，再進行審核。";
            return await Registrations(campId, sessionId, status);
        }

        var previousStatus = reg.Status;
        reg.Status = decision;
        RegistrationAudit.Add(db, reg, decision, User, previousStatus);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = decision == "Approved"
            ? $"已核准報名編號 #{reg.RegistrationId:D4}（{reg.ContactName}）。"
            : $"已駁回報名編號 #{reg.RegistrationId:D4}（{reg.ContactName}），名額已釋出。";

        return RedirectToAction(nameof(Registrations), new { campId, sessionId, status });
    }
}
