using CampRegistration.Data;
using CampRegistration.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampRegistration.Controllers;

[Authorize(Roles = "Admin")]
public class RegistrationHistoryController(CampDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var registrations = await db.Registrations.AsNoTracking()
            .Include(r => r.User).Include(r => r.Session).ThenInclude(s => s.Camp)
            .OrderByDescending(r => r.RegisteredAt).ThenByDescending(r => r.RegistrationId)
            .ToListAsync();

        return View(new RegistrationHistoryIndexViewModel
        {
            Items = registrations.GroupBy(r => new { r.UserId, r.SessionId })
                .Select(group => new RegistrationHistoryItemViewModel
                {
                    LatestRegistration = group.First(),
                    ApplicationCount = group.Count()
                }).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var selected = await db.Registrations.AsNoTracking()
            .Include(r => r.User).Include(r => r.Session).ThenInclude(s => s.Camp)
            .SingleOrDefaultAsync(r => r.RegistrationId == id);
        if (selected is null) return NotFound();

        var applications = await db.Registrations.AsNoTracking()
            .Where(r => r.UserId == selected.UserId && r.SessionId == selected.SessionId)
            .OrderBy(r => r.RegisteredAt).ThenBy(r => r.RegistrationId).ToListAsync();
        var events = await db.RegistrationEvents.AsNoTracking()
            .Where(e => e.Registration.UserId == selected.UserId && e.Registration.SessionId == selected.SessionId)
            .OrderBy(e => e.EventId).ToListAsync();
        return View(new RegistrationHistoryViewModel
        {
            SelectedRegistration = selected, Applications = applications, Events = events
        });
    }
}
