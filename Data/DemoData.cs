using CampRegistration.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace CampRegistration.Data;
public static class DemoData
{
    public static async Task SeedAsync(CampDbContext db, IPasswordHasher<AppUser> hasher)
    {
        if (await db.Users.AnyAsync()) return;
        var admin = new AppUser { Name = "營隊管理員", Email = "admin@example.test", Role = "Admin" };
        admin.PasswordHash = hasher.HashPassword(admin, "Admin123!");
        var member = new AppUser { Name = "示範會員", Email = "member@example.test", Role = "Member", Phone = "0900000000" };
        member.PasswordHash = hasher.HashPassword(member, "Member123!");
        var coding = new Camp { Name = "程式設計探索營", Location = "資訊大樓 301 電腦教室", Description = "從程式邏輯出發，透過網頁實作與小組練習，完成自己的第一個網站作品。適合想認識程式設計、願意動手嘗試的同學。活動包含基礎邏輯、網頁概念與作品交流。" };
        var outdoor = new Camp { Name = "戶外探索與團隊營", Location = "校園草地與鄰近步道", Description = "走出教室，一起進行自然觀察、步道探索與團隊任務。透過合作與分享，體驗不同的學習方式。請穿著適合行走的鞋子，攜帶飲用水。" };
        var archived = new Camp { Name = "創意設計體驗營", Location = "設計大樓工作室", Description = "從日常觀察出發，認識視覺設計與創意發想。此筆資料為下架示範，前台不公開展示，後台仍保留資料。", IsPublished = false };
        var day = DateTime.Today.AddDays(30).AddHours(9);
        var first = new CampSession { Camp = coding, ActivityDate = day, RegistrationStart = DateTime.Today.AddDays(-7), RegistrationEnd = day.AddDays(-5), Capacity = 30 };
        db.AddRange(admin, member, coding, outdoor, archived, first,
            new CampSession { Camp = coding, ActivityDate = day.AddDays(7), RegistrationStart = DateTime.Today.AddDays(-7), RegistrationEnd = day.AddDays(2), Capacity = 20 },
            new CampSession { Camp = outdoor, ActivityDate = day.AddDays(10), RegistrationStart = DateTime.Today.AddDays(-7), RegistrationEnd = day.AddDays(5), Capacity = 25 },
            new Registration { User = member, Session = first, ContactName = member.Name, ContactPhone = member.Phone, ContactEmail = member.Email, RegisteredAt = DateTime.Now, Status = "Pending" });
        await db.SaveChangesAsync();
        await AdditionalDemoCamps.AddAsync(db);
    }
}
