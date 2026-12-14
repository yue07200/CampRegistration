using CampRegistration.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CampRegistration.Controllers;
public class CampsController(CampDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Camps.AsNoTracking().Where(x => x.IsPublished).Include(x => x.Sessions).ThenInclude(x => x.Registrations).AsSplitQuery().OrderBy(x => x.CampId).ToListAsync());
    public async Task<IActionResult> Details(int id)
    {
        var camp = await db.Camps.AsNoTracking().Where(x => x.CampId == id && x.IsPublished).Include(x => x.Sessions).ThenInclude(x => x.Registrations).SingleOrDefaultAsync();
        return camp is null ? NotFound() : View(camp);
    }
}
